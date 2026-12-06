/// <summary>
/// Small timer state model without Unity lifecycle or presentation concerns.
/// </summary>
public sealed class BattleCountdown
{
    public float RemainingSeconds { get; private set; }
    public bool IsRunning { get; private set; }
    public bool IsExpired { get; private set; }

    public void Reset(float durationSeconds)
    {
        RemainingSeconds = durationSeconds;
        IsRunning = false;
        IsExpired = false;
    }

    public void Start()
    {
        IsRunning = true;
    }

    public bool Advance(float elapsedSeconds)
    {
        if (!IsRunning)
            return false;

        RemainingSeconds -= elapsedSeconds;

        if (RemainingSeconds > 0f)
            return false;

        RemainingSeconds = 0f;
        IsRunning = false;
        IsExpired = true;
        return true;
    }

    public void Stop()
    {
        IsRunning = false;
    }
}
