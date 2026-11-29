
public class CharacterFireballState : CharacterState
{
    private const string StartState = "Base Layer.Fireball_Start";
    private const string ChargeState = "Base Layer.Fireball_ChargeLoop";
    private const string ReleaseState = "Base Layer.Fireball_Release";
    
    private bool _releaseRequested;
    
    private bool _hasLaunched;
    
    public CharacterFireballState(BattleCharacter character) : base(character) { }
    
    public override void Enter()
    {
        _releaseRequested = false;
        _hasLaunched = false;
        character.Animator.SetFloat("Speed", 0f);
        character.Animator.CrossFadeInFixedTime(StartState, 0.05f, 0);
        character.ShowChargeBall(true);
    }
    
    public override void ReleaseFireball()
    {
        _releaseRequested = true;
    }
    
    public override void Tick(float deltaTime)
    {
        var animator = character.Animator;

        if (animator.IsInTransition(0))
            return;
        
        var state = animator.GetCurrentAnimatorStateInfo(0);
        
        if (state.IsName(StartState) && state.normalizedTime >= 1f)
        {
            string next = _releaseRequested ? ReleaseState : ChargeState;
            animator.CrossFadeInFixedTime(next, 0.05f, 0);
        }
        else if (state.IsName(ChargeState) && _releaseRequested)
        {
            animator.CrossFadeInFixedTime(ReleaseState, 0.05f, 0);
        }
        else if (state.IsName(ReleaseState))
        {
            if (!_hasLaunched && state.normalizedTime >= 5f / 22f)
            {
                _hasLaunched = true;
                character.LaunchFireball();
            }
            if (state.normalizedTime >= 1f)
            {
                animator.CrossFadeInFixedTime("Base Layer.Idle", 0.05f, 0);
                character.ChangeState(new CharacterMoveState(character));
            }
        }
    }
    
    public override void Exit()
    {
        character.ShowChargeBall(false);
    }
}
