public class LiveEvent
{
    public LivePlatform Platform { get; }
    public LiveEventType Type { get; }
    public string Username { get; }
    public string Message { get; }
    public string GiftId { get; }
    public int Amount { get; }

    public LiveEvent(
        LivePlatform platform,
        LiveEventType type,
        string username,
        string message = null,
        string giftId = null,
        int amount = 0)
    {
        Platform = platform;
        Type = type;
        Username = username;
        Message = message;
        GiftId = giftId;
        Amount = amount;
    }
}