using UnityEngine;
using GameVs.Battle.Protocol;

/// <summary>
///战斗中状态，用于开关输入采集和帧处理，进行血量胜负判断
///
///当某一方血量清零时进入战斗结算状态
/// </summary>
public class BattleRunningState : BattleState
{
    public BattleRunningState(BattleMgr battle) : base(battle) { }
    
    #region 配置
    private const int HostPlayerId = 1;
    private const int GuestPlayerId = 2;
    
    private BattleCharacter _localCharacter;
    private BattleCharacter _opponentCharacter;
    
    private PlayerInputController _inputController;
    #endregion
    
    /// <summary>
    /// 开启输入采集和帧处理
    /// </summary>
    public override void Enter()
    {
        _localCharacter = battle.LocalCharacter.GetComponent<BattleCharacter>();
        _opponentCharacter = battle.OpponentCharacter.GetComponent<BattleCharacter>();
        
        var lockStep = LockStepMgr.Instance;
        lockStep.localPlayerId = battle.IsRoomHost ? HostPlayerId : GuestPlayerId;
        lockStep.StartBattle(battle.BattleId);
        
        var host = battle.IsRoomHost ? _localCharacter : _opponentCharacter;
        var guest = battle.IsRoomHost ? _opponentCharacter : _localCharacter;
        
        lockStep.RegisterPlayer(HostPlayerId, CreateInitialPlayerState(host));
        lockStep.RegisterPlayer(GuestPlayerId, CreateInitialPlayerState(guest));
        
        if (!_localCharacter.TryGetComponent(out _inputController))
            _inputController = _localCharacter.gameObject.AddComponent<PlayerInputController>();
        
        _inputController.StartCollecting(_localCharacter, Camera.main.transform);
    }
    
    /// <summary>
    /// 根据血量判断胜负
    /// </summary>
    /// <param name="deltaTime"></param>
    public override void Tick(float deltaTime)
    {
        bool localDefeated = _localCharacter.CurrentHp <= 0;
        bool opponentDefeated = _opponentCharacter.CurrentHp <= 0;
        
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
    
    /// <summary>
    /// 关闭输入采集和帧处理
    /// </summary>
    public override void Exit()
    {
        if (_inputController != null)
            _inputController.StopCollecting();
        LockStepMgr.Instance.StopBattle();
    }
    
    /// <summary>
    /// 初始化玩家状态
    /// </summary>
    /// <param name="character">玩家</param>
    /// <returns></returns>
    /// <summary>
    /// 从角色初始属性、位置和朝向创建逻辑状态。
    /// </summary>
    private static PlayerState CreateInitialPlayerState(BattleCharacter character)
    {
        Vector3 position = character.transform.position;
        Vector3 forward = Vector3.ProjectOnPlane(
            -character.transform.forward, Vector3.up).normalized;
        
        var state = new PlayerState
        {
            Hp = character.CurrentHp,
            PositionXUnits = checked((int)FixedPoint.ToUnits(position.x)),
            PositionYUnits = checked((int)FixedPoint.ToUnits(position.y)),
            PositionZUnits = checked((int)FixedPoint.ToUnits(position.z)),
            ForwardXUnits = checked((int)FixedPoint.ToUnits(forward.x)),
            ForwardZUnits = checked((int)FixedPoint.ToUnits(forward.z))
        };
        character.BindState(state);
        return state;
    }
}
