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
    
    private const float InputFrameInterval = 0.05f;
    private float _inputElapsed;
    private uint _nextInputFrame;
    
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

        // The character's animations use -right and -forward as their positive axes.
        Transform characterRoot = _character.transform;
        _character.MoveInput = new Vector2(
            Vector3.Dot(worldMove, -characterRoot.right),
            Vector3.Dot(worldMove, -characterRoot.forward));

        _inputElapsed += deltaTime;
        
        while (_inputElapsed >= InputFrameInterval)
        {
            _inputElapsed -= InputFrameInterval;

            var message = new BattleClientMessage
            {
                Input = new BattlePlayerInput
                {
                    TargetFrame = _nextInputFrame,
                    MoveX = Mathf.RoundToInt(worldMove.x * 127f),
                    MoveZ = Mathf.RoundToInt(worldMove.z * 127f)
                }
            };

            NetWorkMgr._kcpAPI.Send(message.ToByteArray());
            _nextInputFrame++;
        }
        
        if (_dodge.WasPressedThisFrame())
        {
            _character.Dodge();
        }
        
        if (_attack.WasPressedThisFrame())
        {
            _character.Attack();
        }
        
        if (_fireball.WasPressedThisFrame())
            _character.PressFireball();
        
        if (_fireball.WasReleasedThisFrame())
            _character.ReleaseFireball();
    }
    
    public override void Exit()
    {
        if (_character != null)
            _character.MoveInput = Vector2.zero;
    }
    
    public void ApplyBattleFrame(BattleFrame frame)
    {
        Transform host = (battle.IsRoomHost
            ? battle.LocalCharacter
            : battle.OpponentCharacter).transform;
        
        Transform guest = (battle.IsRoomHost
            ? battle.OpponentCharacter
            : battle.LocalCharacter).transform;
        
        const float distancePerFrame = 0.1f;
        
        host.position += new Vector3(frame.HostMoveX, 0f, frame.HostMoveZ)
            / 127f * distancePerFrame;
        guest.position += new Vector3(frame.GuestMoveX, 0f, frame.GuestMoveZ)
            / 127f * distancePerFrame;
        
        Debug.Log($"第 {frame.Frame} 帧，房主输入 ({frame.HostMoveX}, {frame.HostMoveZ})，" +
                  $"位置 {host.position:F3}，客人输入 ({frame.GuestMoveX}, {frame.GuestMoveZ})，" +
                  $"位置 {guest.position:F3}");
    }
}
