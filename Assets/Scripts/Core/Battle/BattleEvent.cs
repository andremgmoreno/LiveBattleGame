using System;

public enum FighterSide
{
    Left,
    Right,
    None
}

public enum BattleEventType
{
    Tap,
    Gift
}

public readonly struct BattleEvent
{
    public FighterSide Side { get; }
    public BattleEventType Type { get; }
    public int Value { get; }

    public BattleEvent(FighterSide side, BattleEventType type, int value = 1)
    {
        Side = side;
        Type = type;
        Value = value;
    }
}