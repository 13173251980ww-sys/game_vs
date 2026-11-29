using UnityEngine;

public class CharacterMoveState : CharacterState
{
    public CharacterMoveState(BattleCharacter character)
        : base(character) { }
    
    public override void Tick(float deltaTime)
    {
        Vector2 move = character.MoveInput;

        character.Animator.SetFloat("HSpeed", move.x);
        character.Animator.SetFloat("VSpeed", move.y);
        character.Animator.SetFloat("Speed", move.magnitude);

        Transform root = character.Controller.transform;

        Vector3 direction = -root.right * move.x - root.forward * move.y;

        character.Controller.Move(direction * (character.MaxMoveSpeed * deltaTime));
    }
    
    public override void Dodge()
    {
        character.ChangeState(new CharacterDodgeState(character));
    }
    
    public override void Attack()
    {
        character.ChangeState(new CharacterAttackState(character));
    }
    
    public override void PressFireball()
    {
        character.ChangeState(new CharacterFireballState(character));
    }
}
