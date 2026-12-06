using System;
using UnityEngine;

public class TwitchLiveBridge : MonoBehaviour
{
    [Header("Twitch")]
    [SerializeField] private bool enableTwitch = true;
    [SerializeField] private string channelName = "";

    [Header("Twitch Services")]
    [SerializeField] private TwitchOAuthManager twitchOAuthManager;
    [SerializeField] private TwitchEventSubClient twitchEventSubClient;

    [Header("Game")]
    [SerializeField] private LiveEventRouter liveEventRouter;
    [SerializeField] private BattleController battleController;
    [SerializeField] private GiftReceiver giftReceiver;
    [SerializeField] private LikeBattleEngine likeBattleEngine;
    [SerializeField] private TeamSelectionFloatingEngine teamSelectionFloatingEngine;
    [SerializeField] private CharacterEngine characterEngine;

    [Header("Debug")]
    [SerializeField] private bool enableDebugLogs = true;

    public bool IsEnabled => enableTwitch;
    public bool IsConnected { get; private set; }

    // =========================================================
    // UNITY
    // =========================================================

    private void Awake()
    {
        if (twitchOAuthManager != null)
        {
            twitchOAuthManager.OnAuthenticated +=
                HandleAuthenticated;

            twitchOAuthManager.OnAuthenticationError +=
                HandleAuthenticationError;
        }

        if (twitchEventSubClient != null)
        {
            twitchEventSubClient.OnChatMessage +=
                HandleTwitchChatMessage;

            twitchEventSubClient.OnConnected +=
                HandleEventSubConnected;

            twitchEventSubClient.OnError +=
                HandleEventSubError;
        }
    }

    private void Start()
    {
        if (!enableTwitch)
        {
            Log("Twitch is disabled.");
            return;
        }

        if (!ValidateReferences())
            return;

        Log(
            $"Starting Twitch integration for @{channelName}"
        );

        twitchOAuthManager.Initialize();
    }

    // =========================================================
    // VALIDATION
    // =========================================================

    private bool ValidateReferences()
    {
        bool valid = true;

        if (twitchOAuthManager == null)
        {
            Debug.LogError(
                "[TwitchLiveBridge] TwitchOAuthManager is not assigned."
            );

            valid = false;
        }

        if (twitchEventSubClient == null)
        {
            Debug.LogError(
                "[TwitchLiveBridge] TwitchEventSubClient is not assigned."
            );

            valid = false;
        }

        if (liveEventRouter == null)
        {
            Debug.LogError(
                "[TwitchLiveBridge] LiveEventRouter is not assigned."
            );

            valid = false;
        }

        if (string.IsNullOrWhiteSpace(channelName))
        {
            Debug.LogError(
                "[TwitchLiveBridge] Channel name is missing."
            );

            valid = false;
        }

        return valid;
    }

    // =========================================================
    // AUTHENTICATION
    // =========================================================

    private void HandleAuthenticated()
    {
        if (!enableTwitch)
            return;

        if (twitchOAuthManager == null)
            return;

        Log(
            $"Twitch authenticated as " +
            $"@{twitchOAuthManager.Username}"
        );

        Log(
            $"Twitch User ID: " +
            $"{twitchOAuthManager.UserId}"
        );

        InitializeEventSub();
    }

    private void HandleAuthenticationError(
        string error)
    {
        IsConnected = false;

        Debug.LogError(
            $"[TwitchLiveBridge] " +
            $"Authentication error: {error}"
        );
    }

    // =========================================================
    // EVENTSUB
    // =========================================================

    private void InitializeEventSub()
    {
        if (!enableTwitch)
            return;

        if (twitchEventSubClient == null)
        {
            Debug.LogError(
                "[TwitchLiveBridge] " +
                "Cannot initialize EventSub. " +
                "TwitchEventSubClient is not assigned."
            );

            return;
        }

        Log(
            "OAuth ready. Starting Twitch EventSub..."
        );

        twitchEventSubClient.Connect();
    }

    private void HandleEventSubConnected()
    {
        if (!enableTwitch)
            return;

        IsConnected = true;

        Log(
            "Twitch EventSub WebSocket connected."
        );
    }

    private void HandleEventSubError(
        string error)
    {
        IsConnected = false;

        Debug.LogError(
            $"[TwitchLiveBridge] " +
            $"EventSub error: {error}"
        );
    }

    // =========================================================
    // REAL TWITCH CHAT
    // =========================================================

    private void HandleTwitchChatMessage(
        string username,
        string message)
    {
        if (!enableTwitch)
            return;

        if (liveEventRouter == null)
            return;

        Log(
            $"Twitch Chat → " +
            $"@{username}: {message}"
        );

        // -----------------------------------------
        // LIVE EVENT ROUTER
        // -----------------------------------------

        LiveEvent liveEvent = new LiveEvent(
            LivePlatform.Twitch,
            LiveEventType.Chat,
            username,
            message
        );

        liveEventRouter.Publish(
            liveEvent
        );

        // -----------------------------------------
        // GAME COMMAND
        // -----------------------------------------

        ProcessGameCommand(
            username,
            message
        );
    }

    // =========================================================
    // SHARED CHAT COMMANDS
    // =========================================================

    private void ProcessGameCommand(string username, string message)
    {
        LiveChatCommandProcessor.Process(
            "TwitchLiveBridge",
            username,
            message,
            battleController,
            characterEngine,
            likeBattleEngine,
            teamSelectionFloatingEngine,
            giftReceiver,
            Log
        );
    }

    // =========================================================
    // INTERNAL GIFT
    // Same internal game mechanism as YouTube
    // =========================================================

    private void SendInternalGift(
        string giftId,
        string username)
    {
        if (giftReceiver == null)
        {
            Debug.LogError(
                "[TwitchLiveBridge] " +
                "GiftReceiver is not assigned."
            );

            return;
        }

        Log(
            $"TWITCH COMMAND → " +
            $"{giftId} → @{username}"
        );

        giftReceiver.ReceiveGift(
            giftId,
            username,
            1
        );
    }

    // =========================================================
    // ENABLE / DISABLE
    // =========================================================

    public void SetTwitchEnabled(
        bool enabled)
    {
        if (enableTwitch == enabled)
            return;

        enableTwitch = enabled;

        if (!enableTwitch)
        {
            StopTwitch();
        }
        else
        {
            StartTwitch();
        }
    }

    private void StartTwitch()
    {
        if (!ValidateReferences())
            return;

        Log("Enabling Twitch...");

        twitchOAuthManager.Initialize();
    }

    private void StopTwitch()
    {
        Log("Disabling Twitch...");

        IsConnected = false;

        if (twitchEventSubClient != null)
        {
            twitchEventSubClient.Disconnect();
        }
    }

    // =========================================================
    // SIMULATION
    // =========================================================

    public void SimulateTwitchChat(
        string username,
        string message)
    {
        if (!enableTwitch)
            return;

        if (liveEventRouter == null)
            return;

        Log(
            $"SIMULATED TWITCH CHAT → " +
            $"@{username}: {message}"
        );

        // -----------------------------------------
        // LIVE EVENT ROUTER
        // -----------------------------------------

        LiveEvent liveEvent = new LiveEvent(
            LivePlatform.Twitch,
            LiveEventType.Chat,
            username,
            message
        );

        liveEventRouter.Publish(
            liveEvent
        );

        // -----------------------------------------
        // GAME COMMAND
        // -----------------------------------------

        ProcessGameCommand(
            username,
            message
        );
    }

    public void SimulateTwitchFollow(
        string username)
    {
        if (!enableTwitch)
            return;

        if (liveEventRouter == null)
            return;

        Log(
            $"SIMULATED TWITCH FOLLOW → " +
            $"@{username}"
        );

        LiveEvent liveEvent = new LiveEvent(
            LivePlatform.Twitch,
            LiveEventType.Follow,
            username
        );

        liveEventRouter.Publish(
            liveEvent
        );
    }

    public void SimulateTwitchCheer(
        string username,
        int bits,
        string message = null)
    {
        if (!enableTwitch)
            return;

        if (liveEventRouter == null)
            return;

        Log(
            $"SIMULATED TWITCH CHEER → " +
            $"@{username} | Bits={bits}"
        );

        LiveEvent liveEvent = new LiveEvent(
            LivePlatform.Twitch,
            LiveEventType.Cheer,
            username,
            message,
            null,
            bits
        );

        liveEventRouter.Publish(
            liveEvent
        );
    }

    public void SimulateTwitchSubscription(
        string username)
    {
        if (!enableTwitch)
            return;

        if (liveEventRouter == null)
            return;

        Log(
            $"SIMULATED TWITCH SUBSCRIPTION → " +
            $"@{username}"
        );

        LiveEvent liveEvent = new LiveEvent(
            LivePlatform.Twitch,
            LiveEventType.Subscription,
            username
        );

        liveEventRouter.Publish(
            liveEvent
        );
    }

    public void SimulateTwitchReaction(
        string username,
        int amount)
    {
        if (!enableTwitch)
            return;

        if (liveEventRouter == null)
            return;

        Log(
            $"SIMULATED TWITCH REACTION → " +
            $"@{username} | Amount={amount}"
        );

        LiveEvent liveEvent = new LiveEvent(
            LivePlatform.Twitch,
            LiveEventType.Like,
            username,
            null,
            null,
            amount
        );

        liveEventRouter.Publish(
            liveEvent
        );
    }

    // =========================================================
    // SIMULATED INTERNAL GAME GIFTS
    // These are only for testing.
    // =========================================================

    public void SimulateTwitchGift(
        string username,
        string giftId,
        int amount)
    {
        if (!enableTwitch)
            return;

        Log(
            $"SIMULATED TWITCH POWER → " +
            $"@{username} | " +
            $"Gift={giftId} | " +
            $"Amount={amount}"
        );

        if (giftReceiver == null)
        {
            Debug.LogError(
                "[TwitchLiveBridge] " +
                "GiftReceiver is not assigned."
            );

            return;
        }

        for (int i = 0; i < amount; i++)
        {
            SendInternalGift(
                giftId,
                username
            );
        }
    }

    // =========================================================
    // CLEANUP
    // =========================================================

    private void OnDestroy()
    {
        if (twitchOAuthManager != null)
        {
            twitchOAuthManager.OnAuthenticated -=
                HandleAuthenticated;

            twitchOAuthManager.OnAuthenticationError -=
                HandleAuthenticationError;
        }

        if (twitchEventSubClient != null)
        {
            twitchEventSubClient.OnChatMessage -=
                HandleTwitchChatMessage;

            twitchEventSubClient.OnConnected -=
                HandleEventSubConnected;

            twitchEventSubClient.OnError -=
                HandleEventSubError;
        }

        StopTwitch();
    }

    // =========================================================
    // DEBUG
    // =========================================================

    private void Log(
        string message)
    {
        if (!enableDebugLogs)
            return;

        Debug.Log(
            $"[TwitchLiveBridge] {message}"
        );
    }
}