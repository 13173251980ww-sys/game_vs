public class CharacterAttackState : CharacterState
{
    public CharacterAttackState(BattleCharacter character) : base(character) { }
    
    public override void Enter()
    {
        character.Animator.SetFloat("Speed", 0f);

        character.Animator.CrossFadeInFixedTime(
            "Base Layer.Attack1",
            0.05f,
            0);
    }

    public override void Tick(float deltaTime)
    {
        var animator = character.Animator;
        
        if (animator.IsInTransition(0))
            return;

        var animationState = animator.GetCurrentAnimatorStateInfo(0);
        
        if (animationState.IsName("Base Layer.Attack1") &&
            animationState.normalizedTime >= 1f)
        {
            character.ChangeState(new CharacterMoveState(character));
        }
    }

    public override void Exit()
    {
        character.Animator.CrossFadeInFixedTime(
            "Base Layer.Idle",
            0.05f,
            0);
    }
}
