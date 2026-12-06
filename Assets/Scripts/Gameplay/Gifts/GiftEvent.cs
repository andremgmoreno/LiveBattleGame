public class GiftEvent
{
    public string giftId;
    public string team;
    public int points;
    public string username;
    public int amount;

    public GiftEvent(
        string giftId,
        string team,
        int points,
        string username,
        int amount)
    {
        this.giftId = giftId;
        this.team = team;
        this.points = points;
        this.username = username;
        this.amount = amount;
    }
}