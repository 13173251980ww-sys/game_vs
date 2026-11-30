using UnityEngine;
using UnityEngine.InputSystem;

public class BattleRunningState : BattleState
{
    private InputAction _move;
    private InputAction _dodge;
    private InputAction _attack;
    private InputAction _fireball;
    private BattleCharacter _character;
    private BattleHealth _localHealth;
    private BattleHealth _opponentHealth;
    
    public BattleRunningState(BattleMgr battle) : base(battle) { }
    
    public override void Enter()
    {
        _move = InputSystem.actions.FindAction("Player/Move");
        _dodge = InputSystem.actions.FindAction("Player/Dodge");
        _character = battle.LocalCharacter.GetComponent<BattleCharacter>();
        _attack = InputSystem.actions.FindAction("Player/Attack");
        _fireball = InputSystem.actions.FindAction("Player/Fireball");
        _localHealth = battle.LocalCharacter.GetComponent<BattleHealth>();
        _opponentHealth = battle.OpponentCharacter.GetComponent<BattleHealth>();
    }
    
    public override void Tick(float deltaTime)
    {
        bool localDefeated = _localHealth.CurrentHp <= 0;
        bool opponentDefeated = _opponentHealth.CurrentHp <= 0;
        
        if (localDefeated || opponentDefeated)
        {
            bool hostWon = battle.IsRoomHost ? opponentDefeated : localDefeated;
            BattleOutcome outcome = localDefeated && opponentDefeated
                ? BattleOutcome.Draw
                : hostWon ? BattleOutcome.HostWin : BattleOutcome.GuestWin;
            
            battle.ChangeState(new BattleResultState(battle, outcome));
            return;
        }
        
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
