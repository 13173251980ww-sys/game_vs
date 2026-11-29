using UnityEngine;
using UnityEngine.InputSystem;

public class BattleRunningState : BattleState
{
    private InputAction _move;
    private InputAction _dodge;
    private InputAction _attack;
    private InputAction _fireball;
    private BattleCharacter _character;
    
    public BattleRunningState(BattleMgr battle) : base(battle) { }
    
    public override void Enter()
    {
        _move = InputSystem.actions.FindAction("Player/Move");
        _dodge = InputSystem.actions.FindAction("Player/Dodge");
        _character = battle.LocalCharacter.GetComponent<BattleCharacter>();
        _attack = InputSystem.actions.FindAction("Player/Attack");
        _fireball = InputSystem.actions.FindAction("Player/Fireball");
    }
    
    public override void Tick(float deltaTime)
    {
        Vector2 move = _move.ReadValue<Vector2>();

        _character.MoveInput = move;
        
        if (_dodge.WasPressedThisFrame())
        {
            _character.Dodge();
        }
        
        if (_attack.WasPressedThisFrame())
        {
            _character.Attack();
        }
        
        if (_fireball.WasPressedThisFrame())
            _character.PressFireball();

        if (_fireball.WasReleasedThisFrame())
            _character.ReleaseFireball();
    }
    
    public override void Exit()
    {
        if (_character != null)
            _character.MoveInput = Vector2.zero;
    }
}