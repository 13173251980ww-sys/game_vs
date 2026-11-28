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

    public virtual void Tick(float deltaTime) { }

    public virtual void Exit() { }
}