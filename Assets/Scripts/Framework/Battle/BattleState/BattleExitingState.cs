using UnityEngine;

public class BattleExitingState : BattleState
{
    public BattleExitingState(BattleMgr battle) : base(battle) { }

    public override void Enter()
    {
        var localCharacter = battle.LocalCharacter;

        if (localCharacter != null &&
            localCharacter.TryGetComponent<BattleCharacter>(out var control))
        {
            control.MoveInput = Vector2.zero;
            
            control.enabled = false;
        }

        UIMgr.Instance.HidePanel<BattlePanel>();
    }
}