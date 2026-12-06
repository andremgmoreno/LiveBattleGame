public class BattleAction
{
    public FighterSide Side { get; }
    public BattleActionType Type { get; }
    public string GiftId { get; }
    public string Username { get; }

    public BattleAction(
        FighterSide side,
        BattleActionType type,
        string giftId = null,
        string username = null)
    {
        Side = side;
        Type = type;
        GiftId = giftId;
        Username = username;
    }

    public enum BattleActionType
    {
        StrongAttack,
        Gift
    }
}