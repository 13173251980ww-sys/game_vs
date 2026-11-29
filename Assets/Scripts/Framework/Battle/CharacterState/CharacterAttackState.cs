using System.Collections.Generic;

public class CharacterAttackState : CharacterState
{
    private readonly Queue<int> _attackQueue = new();
    private int _attackIndex;
    
    public CharacterAttackState(BattleCharacter character)
        : base(character) { }
    
    public override void Enter()
    {
        _attackQueue.Clear();
        _attackIndex = 1;
        
        character.Animator.SetFloat("Speed", 0f);
        
        PlayAttack();
    }
    
    public override void Attack()
    {
        int nextIndex = _attackIndex + _attackQueue.Count + 1;
        
        if (nextIndex <= 3)
            _attackQueue.Enqueue(nextIndex);
    }

    public override void Tick(float deltaTime)
    {
        var animator = character.Animator;
        
        if (animator.IsInTransition(0))
            return;

        var animationState = animator.GetCurrentAnimatorStateInfo(0);
        string stateName = $"Base Layer.Attack{_attackIndex}";
        
        if (!animationState.IsName(stateName) ||
            animationState.normalizedTime < 1f)
        {
            return;
        }
        
        if (_attackQueue.Count > 0)
        {
            _attackIndex = _attackQueue.Dequeue();
            PlayAttack();
        }
        else
        {
            character.ChangeState(new CharacterMoveState(character));
        }
    }
    
    private void PlayAttack()
    {
        character.Animator.CrossFadeInFixedTime(
            $"Base Layer.Attack{_attackIndex}",
            0.05f,
            0);
    }
    
    public override void Exit()
    {
        _attackQueue.Clear();

        character.Animator.CrossFadeInFixedTime(
            "Base Layer.Idle",
            0.05f,
            0);
    }
}
