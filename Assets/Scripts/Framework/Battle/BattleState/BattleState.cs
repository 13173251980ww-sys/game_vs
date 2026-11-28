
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
