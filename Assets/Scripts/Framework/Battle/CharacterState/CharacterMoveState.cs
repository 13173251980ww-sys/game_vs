using UnityEngine;

public class CharacterMoveState : CharacterState
{
    public CharacterMoveState(BattleCharacter character)
        : base(character) { }
    
    public override void Attack()
    {
        character.ChangeState(new CharacterAttackState(character));
    }
    
    public override void PressFireball()
    {
        character.ChangeState(new CharacterFireballState(character));
    }
}
