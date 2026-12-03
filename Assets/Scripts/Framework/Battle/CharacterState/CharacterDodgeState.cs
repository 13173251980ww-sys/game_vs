using UnityEngine;

public class CharacterDodgeState : CharacterState
{
    private const int DodgeFrameCount = 10;
    private const float DodgeDistance = 0.62f;
    
    private Vector3 _direction;
    private int _framesLeft;
    
    public CharacterDodgeState(BattleCharacter character)
        : base(character) { }
    
    public override void Enter()
    {
        Vector2 move = character.MoveInput;
        string animationState = GetDodgeState(move);

        Transform root = character.Controller.transform;

        _direction = animationState switch
        {
            "Base Layer.DodgeLeft"    => root.right,
            "Base Layer.DodgeRight"   => -root.right,
            "Base Layer.DodgeForward" => -root.forward,
            _                         => root.forward
        };
        
        _framesLeft = DodgeFrameCount;
        
        character.Animator.CrossFadeInFixedTime(
            animationState,
            0.05f,
            0);
    }
    
    public override bool TryMoveOnBattleFrame()
    {
        character.Controller.Move(_direction * (DodgeDistance / DodgeFrameCount));
        _framesLeft--;
        
        if (_framesLeft == 0)
        {
            character.ChangeState(new CharacterMoveState(character));
        }
        
        return true;
    }
    
    private string GetDodgeState(Vector2 move)
    {
        if (move.sqrMagnitude < 0.01f)
            return "Base Layer.DodgeBackward";

        if (Mathf.Abs(move.x) > Mathf.Abs(move.y))
        {
            return move.x > 0f ? "Base Layer.DodgeRight" : "Base Layer.DodgeLeft";
        }

        return move.y > 0f ? "Base Layer.DodgeForward" : "Base Layer.DodgeBackward";
    }
}

