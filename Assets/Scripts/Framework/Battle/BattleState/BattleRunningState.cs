using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using GameVs.Battle.Protocol;
using Google.Protobuf;

public class BattleRunningState : BattleState
{
    private InputAction _move;
    private InputAction _dodge;
    private InputAction _attack;
    private InputAction _fireball;
    private Transform _movementCamera;
    private BattleCharacter _character;
    private BattleHealth _localHealth;
    private BattleHealth _opponentHealth;
    
    private bool _dodgePending;
    private bool _attackPending;
    private bool _fireballPressedPending;
    private bool _fireballReleasedPending;
    private const float InputFrameInterval = 0.05f;
    private float _inputElapsed;
    private uint _nextInputFrame;
    
    private readonly List<FireballProjectile> _fireballs = new();
    
    public BattleRunningState(BattleMgr battle) : base(battle) { }
    
    public override void Enter()
    {
        _movementCamera = Camera.main.transform;
        _move = InputSystem.actions.FindAction("Player/Move");
        _dodge = InputSystem.actions.FindAction("Player/Dodge");
        _character = battle.LocalCharacter.GetComponent<BattleCharacter>();
        _attack = InputSystem.actions.FindAction("Player/Attack");
        _fireball = InputSystem.actions.FindAction("Player/Fireball");
        _localHealth = battle.LocalCharacter.GetComponent<BattleHealth>();
        _opponentHealth = battle.OpponentCharacter.GetComponent<BattleHealth>();
        
        _inputElapsed = 0f;
        _nextInputFrame = 1;
    }
    
    public override void Tick(float deltaTime)
    {
        bool localDefeated = _localHealth.CurrentHp <= 0;
        bool opponentDefeated = _opponentHealth.CurrentHp <= 0;
        
        if (localDefeated || opponentDefeated)
        {
            bool hostWon = battle.IsRoomHost ? opponentDefeated : localDefeated;
            BattleOutcome outcome = localDefeated && opponentDefeated
                ? BattleOutcome.Draw
                : hostWon ? BattleOutcome.HostWin : BattleOutcome.GuestWin;
            
            battle.ChangeState(new BattleResultState(battle, outcome));
            return;
        }
        
        Vector2 move = _move.ReadValue<Vector2>();
        Vector3 cameraForward = Vector3.ProjectOnPlane(_movementCamera.forward, Vector3.up).normalized;
        Vector3 cameraRight = Vector3.Cross(Vector3.up, cameraForward);
        Vector3 worldMove = cameraRight * move.x + cameraForward * move.y;
        
        Transform characterRoot = _character.transform;
        _character.MoveInput = new Vector2(
            Vector3.Dot(worldMove, -characterRoot.right),
            Vector3.Dot(worldMove, -characterRoot.forward));
        
        _inputElapsed += deltaTime;
        
        if (_dodge.WasPressedThisFrame())
            _dodgePending = true;
        
        while (_inputElapsed >= InputFrameInterval)
        {
            _inputElapsed -= InputFrameInterval;
            
            var message = new BattleClientMessage
            {
                Input = new BattlePlayerInput
                {
                    TargetFrame = _nextInputFrame,
                    MoveX = Mathf.RoundToInt(worldMove.x * 127f),
                    MoveZ = Mathf.RoundToInt(worldMove.z * 127f),
                    DodgePressed = _dodgePending,
                    AttackPressed = _attackPending,
                    FireballPressed = _fireballPressedPending,
                    FireballReleased = _fireballReleasedPending
                }
            };
            
            NetWorkMgr._kcpAPI.Send(message.ToByteArray());
            if (_dodgePending)
                Debug.Log($"第 {_nextInputFrame} 帧上报闪避");
            
            _dodgePending = false;
            
            if (_attackPending)
                Debug.Log($"第 {_nextInputFrame} 帧上报普攻");
            
            _attackPending = false;
            
            if (_fireballPressedPending)
                Debug.Log($"第 {_nextInputFrame} 帧上报火球按下");
            
            if (_fireballReleasedPending)
                Debug.Log($"第 {_nextInputFrame} 帧上报火球松开");
            
            _fireballPressedPending = false;
            _fireballReleasedPending = false;
            
            _nextInputFrame++;
        }
        
        if (_attack.WasPressedThisFrame())
            _attackPending = true;
        
        if (_fireball.WasPressedThisFrame())
            _fireballPressedPending = true;
        
        if (_fireball.WasReleasedThisFrame())
            _fireballReleasedPending = true;
    }
    
    public override void Exit()
    {
        if (_character != null)
            _character.MoveInput = Vector2.zero;
    }
    
    public void ApplyBattleFrame(BattleFrame frame)
    {
        BattleCharacter host = (battle.IsRoomHost
            ? battle.LocalCharacter
            : battle.OpponentCharacter).GetComponent<BattleCharacter>();
        
        BattleCharacter guest = (battle.IsRoomHost
            ? battle.OpponentCharacter
            : battle.LocalCharacter).GetComponent<BattleCharacter>();
        
        if (frame.HostDodgePressed)
            TriggerDodge(host, frame.HostMoveX, frame.HostMoveZ);
        
        if (frame.GuestDodgePressed)
            TriggerDodge(guest, frame.GuestMoveX, frame.GuestMoveZ);
        
        const float distancePerFrame = 0.1f;
        
        if (!host.TryMoveOnBattleFrame())
            host.transform.position += new Vector3(frame.HostMoveX, 0f, frame.HostMoveZ)
                / 127f * distancePerFrame;
        
        if (!guest.TryMoveOnBattleFrame())
            guest.transform.position += new Vector3(frame.GuestMoveX, 0f, frame.GuestMoveZ)
                / 127f * distancePerFrame;
        
        if (_fireballs.Count > 0)
            Physics.SyncTransforms();
        
        for (int i = _fireballs.Count - 1; i >= 0; i--)
        {
            var fireball = _fireballs[i];

            if (fireball == null || !fireball.AdvanceBattleFrame(InputFrameInterval, frame.Frame))
                _fireballs.RemoveAt(i);
        }
        
        host.TickBattleFrame(frame.Frame);
        guest.TickBattleFrame(frame.Frame);
        
        if(frame.HostAttackPressed)
            host.Attack();
        
        if(frame.GuestAttackPressed)
            guest.Attack();
        
        if (frame.HostFireballPressed)
            host.PressFireball();
        
        if (frame.HostFireballReleased)
            host.ReleaseFireball();
        
        if (frame.GuestFireballPressed)
            guest.PressFireball();
        
        if (frame.GuestFireballReleased)
            guest.ReleaseFireball();
        
        Debug.Log($"第 {frame.Frame} 帧，房主输入 ({frame.HostMoveX}, {frame.HostMoveZ})，" +
                  $"位置 {host.transform.position:F3}，客人输入 ({frame.GuestMoveX}, {frame.GuestMoveZ})，" +
                  $"位置 {guest.transform.position:F3}");
    }
    
    private static void TriggerDodge(BattleCharacter character, int moveX, int moveZ)
    {
        Transform root = character.transform;
        Vector3 worldMove = new Vector3(moveX, 0f, moveZ) / 127f;
        
        character.MoveInput = new Vector2(
            Vector3.Dot(worldMove, -root.right),
            Vector3.Dot(worldMove, -root.forward));
        
        character.Dodge();
    }
    
    public void RegisterFireball(FireballProjectile fireball)
    {
        _fireballs.RemoveAll(item => item == null);
        _fireballs.Add(fireball);

        Debug.Log($"登记火球，场上火球数：{_fireballs.Count}");
    }
}
