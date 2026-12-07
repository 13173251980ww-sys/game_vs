
/// <summary>
/// 战斗状态机基类，为子状态机提供Enter,Tick,Exit三个虚方法
/// </summary>
public abstract class BattleState
{
    protected readonly BattleMgr battle;
    
    protected BattleState(BattleMgr battle)
    {
        this.battle = battle;
    }

    public virtual void Enter() { }
    
    public virtual void Tick(float deltaTime) { }
    
    public virtual void Exit() { }
}
