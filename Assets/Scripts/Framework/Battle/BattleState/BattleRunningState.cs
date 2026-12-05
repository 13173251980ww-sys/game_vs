using System.Collections.Generic;
using UnityEngine;
using GameVs.Battle.Protocol;

public class BattleRunningState : BattleState
{
    private const int HostPlayerId = 1;
    private const int GuestPlayerId = 2;
    
    private BattleHealth _localHealth;
    private BattleHealth _opponentHealth;
    
    private const float InputFrameInterval = 0.05f;
    
    private readonly List<FireballProjectile> _fireballs = new();
    
    public BattleRunningState(BattleMgr battle) : base(battle) { }
    
    private PlayerInputController _inputController;
    public override void Enter()
    {
        _localHealth = battle.LocalCharacter.GetComponent<BattleHealth>();
        _opponentHealth = battle.OpponentCharacter.GetComponent<BattleHealth>();

        var lockStep = LockStepMgr.Instance;
        lockStep.localPlayerId = battle.IsRoomHost ? HostPlayerId : GuestPlayerId;
        lockStep.StartBattle(battle.BattleId);
        
        var host = battle.IsRoomHost ? battle.LocalCharacter : battle.OpponentCharacter;
        var guest = battle.IsRoomHost ? battle.OpponentCharacter : battle.LocalCharacter;

        lockStep.RegisterPlayer(HostPlayerId, CreateInitialPlayerState(host));
        lockStep.RegisterPlayer(GuestPlayerId, CreateInitialPlayerState(guest));
        
        var character = battle.LocalCharacter.GetComponent<BattleCharacter>();

        if (!character.TryGetComponent(out _inputController))
            _inputController = character.gameObject.AddComponent<PlayerInputController>();

        _inputController.StartCollecting(character, Camera.main.transform);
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
    }
    
    public override void Exit()
    {
        if (_inputController != null)
            _inputController.StopCollecting();
        LockStepMgr.Instance.StopBattle();
    }
    
    private static PlayerState CreateInitialPlayerState(GameObject role)
    {
        Vector3 position = role.transform.position;
        Vector3 forward = Vector3.ProjectOnPlane(
            -role.transform.forward, Vector3.up).normalized;

        var health = role.GetComponent<BattleHealth>();
        var state = new PlayerState
        {
            X = position.x,
            Y = position.y,
            Z = position.z,
            Hp = health.CurrentHp,
            ForwardX = forward.x,
            ForwardZ = forward.z
        };
        health.BindState(state);
        return state;
    }
    
    public void ApplyBattleFrame(FrameData frame)
    {
        if (!frame.Inputs.TryGetValue(HostPlayerId, out var hostInput) ||
            !frame.Inputs.TryGetValue(GuestPlayerId, out var guestInput))
        {
            return;
        }
        
        BattleCharacter host = (battle.IsRoomHost
            ? battle.LocalCharacter
            : battle.OpponentCharacter).GetComponent<BattleCharacter>();
        
        BattleCharacter guest = (battle.IsRoomHost
            ? battle.OpponentCharacter
            : battle.LocalCharacter).GetComponent<BattleCharacter>();
        
        if (hostInput.DodgePressed)
            TriggerDodge(host, hostInput.MoveX, hostInput.MoveZ);
        
        if (guestInput.DodgePressed)
            TriggerDodge(guest, guestInput.MoveX, guestInput.MoveZ);
        
        const float distancePerFrame = 0.1f;
        
        if (!host.TryMoveOnBattleFrame())
            host.transform.position += new Vector3(hostInput.MoveX, 0f, hostInput.MoveZ)
                / 127f * distancePerFrame;
        
        if (!guest.TryMoveOnBattleFrame())
            guest.transform.position += new Vector3(guestInput.MoveX, 0f, guestInput.MoveZ)
                / 127f * distancePerFrame;
        
        if (_fireballs.Count > 0)
            Physics.SyncTransforms();
        
        for (int i = _fireballs.Count - 1; i >= 0; i--)
        {
            var fireball = _fireballs[i];

            if (fireball == null || !fireball.AdvanceBattleFrame(InputFrameInterval, frame.FrameIndex))
                _fireballs.RemoveAt(i);
        }
        
        host.TickBattleFrame(frame.FrameIndex);
        guest.TickBattleFrame(frame.FrameIndex);
        
        if(hostInput.AttackPressed)
            host.Attack();
        
        if(guestInput.AttackPressed)
            guest.Attack();
        
        if (hostInput.FireballPressed)
            host.PressFireball();
        
        if (hostInput.FireballReleased)
            host.ReleaseFireball();
        
        if (guestInput.FireballPressed)
            guest.PressFireball();
        
        if (guestInput.FireballReleased)
            guest.ReleaseFireball();
        
        Debug.Log($"第 {frame.FrameIndex} 帧，房主输入 ({hostInput.MoveX}, {hostInput.MoveZ})，" +
                  $"位置 {host.transform.position:F3}，客人输入 ({guestInput.MoveX}, {guestInput.MoveZ})，" +
                  $"位置 {guest.transform.position:F3}");
    }
    
    private void TriggerDodge(BattleCharacter character, int moveX, int moveZ)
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
