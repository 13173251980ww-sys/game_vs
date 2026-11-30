using System;

public enum BattleOutcome
{
    HostWin = 1,
    GuestWin = 2,
    Draw = 3
}

[Serializable]
public class BattleSettlement
{
    public string battleId;
    public BattleOutcome outcome;
}
