public abstract class CharacterState
{
    protected readonly BattleCharacter character;

    protected CharacterState(BattleCharacter character)
    {
        this.character = character;
    }

    public virtual void Enter() { }
    
    public virtual void Dodge() { }
    
    public virtual void Attack() { }
    
    public virtual void PressFireball() { }

    public virtual void ReleaseFireball() { }

    public virtual void Tick(float deltaTime) { }

    public virtual bool TryMoveOnBattleFrame() => false;
    
    public virtual void TickBattleFrame(uint frameNumber) { }

    public virtual void Exit() { }
}
