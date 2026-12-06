using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;
using NativeWebSocket;

public class TwitchEventSubClient : MonoBehaviour
{
    private const string EventSubUrl =
        "wss://eventsub.wss.twitch.tv/ws";

    private const string SubscriptionEndpoint =
        "https://api.twitch.tv/helix/eventsub/subscriptions";

    [Header("References")]
    [SerializeField] private TwitchOAuthManager twitchOAuthManager;

    [Header("Debug")]
    [SerializeField] private bool enableDebugLogs = true;

    private WebSocket webSocket;

    private string currentSessionId;
    private string reconnectUrl;

    private bool isConnecting;
    private bool shouldReconnect;

    public bool IsConnected =>
        webSocket != null &&
        webSocket.State == WebSocketState.Open;

    public event Action<string, string> OnChatMessage;
    public event Action OnConnected;
    public event Action<string> OnError;

    [Serializable]
    private class EventSubMessage
    {
        public EventSubMetadata metadata;
        public EventSubPayload payload;
    }

    [Serializable]
    private class EventSubMetadata
    {
        public string message_id;
        public string message_type;
        public string message_timestamp;
        public string subscription_type;
        public string subscription_version;
    }

    [Serializable]
    private class EventSubPayload
    {
        public EventSubSession session;
        public EventSubSubscription subscription;
        public EventSubEventData @event;
    }

    [Serializable]
    private class EventSubSession
    {
        public string id;
        public string status;
        public string reconnect_url;
    }

    [Serializable]
    private class EventSubSubscription
    {
        public string id;
        public string status;
        public string type;
        public string version;
    }

    [Serializable]
    private class EventSubEventData
    {
        public string chatter_user_id;
        public string chatter_user_login;
        public string chatter_user_name;

        public string broadcaster_user_id;
        public string broadcaster_user_login;
        public string broadcaster_user_name;

        public string message_id;
        public EventSubChatMessage message;

        public string color;
    }

    [Serializable]
    private class EventSubChatMessage
    {
        public string text;
    }

    [Serializable]
    private class SubscriptionRequest
    {
        public string type;
        public string version;
        public SubscriptionCondition condition;
        public SubscriptionTransport transport;
    }

    [Serializable]
    private class SubscriptionCondition
    {
        public string broadcaster_user_id;
        public string user_id;
    }

    [Serializable]
    private class SubscriptionTransport
    {
        public string method;
        public string session_id;
    }

    private void Awake()
    {
        if (twitchOAuthManager == null)
        {
            Debug.LogError(
                "[TwitchEventSubClient] TwitchOAuthManager is not assigned."
            );
        }
    }

    public void Connect()
    {
        if (twitchOAuthManager == null)
        {
            ReportError(
                "TwitchOAuthManager is not assigned."
            );

            return;
        }

        if (!twitchOAuthManager.IsAuthenticated)
        {
            ReportError(
                "Cannot connect EventSub: Twitch is not authenticated."
            );

            return;
        }

        if (IsConnected || isConnecting)
        {
            Log("EventSub is already connected or connecting.");
            return;
        }

        shouldReconnect = true;

        StartCoroutine(
            ConnectRoutine(
                EventSubUrl
            )
        );
    }

    private IEnumerator ConnectRoutine(string url)
    {
        isConnecting = true;

        Log($"Connecting EventSub WebSocket...");

        webSocket = new WebSocket(url);

        webSocket.OnOpen += HandleWebSocketOpen;
        webSocket.OnError += HandleWebSocketError;
        webSocket.OnClose += HandleWebSocketClose;
        webSocket.OnMessage += HandleWebSocketMessage;

        var connectTask = webSocket.Connect();

        while (!connectTask.IsCompleted)
            yield return null;

        isConnecting = false;

        if (connectTask.IsFaulted)
        {
            ReportError(
                "EventSub connection failed."
            );
        }
    }

    private void HandleWebSocketOpen()
    {
        Log("EventSub WebSocket connected.");

        OnConnected?.Invoke();
    }

    private void HandleWebSocketError(string error)
    {
        ReportError(
            $"EventSub WebSocket error: {error}"
        );
    }

    private void HandleWebSocketClose(
        WebSocketCloseCode closeCode)
    {
        Log(
            $"EventSub WebSocket closed: {closeCode}"
        );

        isConnecting = false;

        if (shouldReconnect)
        {
            Log(
                "EventSub connection closed. Reconnecting..."
            );

            StartCoroutine(
                ReconnectAfterDelay()
            );
        }
    }

    private IEnumerator ReconnectAfterDelay()
    {
        yield return new WaitForSeconds(3f);

        if (!shouldReconnect)
            yield break;

        string url = string.IsNullOrWhiteSpace(reconnectUrl)
            ? EventSubUrl
            : reconnectUrl;

        reconnectUrl = null;

        yield return StartCoroutine(
            ConnectRoutine(url)
        );
    }

    private void HandleWebSocketMessage(byte[] bytes)
    {
        string json =
            Encoding.UTF8.GetString(bytes);

        Log(
            $"EventSub message received: {json}"
        );

        EventSubMessage message;

        try
        {
            message =
                JsonUtility.FromJson<EventSubMessage>(
                    json
                );
        }
        catch (Exception ex)
        {
            ReportError(
                $"Could not parse EventSub message: {ex.Message}"
            );

            return;
        }

        if (message == null ||
            message.metadata == null)
        {
            return;
        }

        switch (message.metadata.message_type)
        {
            case "session_welcome":
                HandleSessionWelcome(message);
                break;

            case "session_reconnect":
                HandleSessionReconnect(message);
                break;

            case "notification":
                HandleNotification(message);
                break;

            case "revocation":
                HandleRevocation(message);
                break;
        }
    }

    private void HandleSessionWelcome(
        EventSubMessage message)
    {
        if (message.payload == null ||
            message.payload.session == null)
        {
            ReportError(
                "EventSub welcome message has no session."
            );

            return;
        }

        currentSessionId =
            message.payload.session.id;

        Log(
            $"EventSub session established: {currentSessionId}"
        );

        StartCoroutine(
            CreateChatSubscription()
        );
    }

    private void HandleSessionReconnect(
        EventSubMessage message)
    {
        if (message.payload == null ||
            message.payload.session == null)
        {
            return;
        }

        reconnectUrl =
            message.payload.session.reconnect_url;

        Log(
            "Twitch requested WebSocket reconnect."
        );

        StartCoroutine(
            ReconnectUsingNewUrl()
        );
    }

    private IEnumerator ReconnectUsingNewUrl()
    {
        yield return new WaitForSeconds(1f);

        if (!string.IsNullOrWhiteSpace(reconnectUrl))
        {
            shouldReconnect = true;

            if (webSocket != null)
            {
                var closeTask =
                    webSocket.Close();

                while (!closeTask.IsCompleted)
                    yield return null;
            }
        }
    }

    private void HandleNotification(
    EventSubMessage message)
    {
        if (message.payload == null ||
            message.payload.@event == null)
        {
            return;
        }

        if (message.metadata.subscription_type !=
            "channel.chat.message")
        {
            return;
        }

        EventSubEventData eventData =
            message.payload.@event;

        string username =
            !string.IsNullOrWhiteSpace(
                eventData.chatter_user_name)
                ? eventData.chatter_user_name
                : eventData.chatter_user_login;

        string chatMessage =
            eventData.message != null
                ? eventData.message.text
                : null;

        Log(
            $"TWITCH CHAT → @{username}: {chatMessage}"
        );

        OnChatMessage?.Invoke(
            username,
            chatMessage
        );
    }

    private void HandleRevocation(
        EventSubMessage message)
    {
        Debug.LogError(
            "Twitch revoked an EventSub subscription."
        );
    }

    private IEnumerator CreateChatSubscription()
    {
        if (string.IsNullOrWhiteSpace(
            currentSessionId))
        {
            ReportError(
                "Cannot create subscription: session ID missing."
            );

            yield break;
        }

        if (twitchOAuthManager == null ||
            !twitchOAuthManager.IsAuthenticated)
        {
            ReportError(
                "Cannot create subscription: Twitch is not authenticated."
            );

            yield break;
        }

        SubscriptionRequest subscription =
            new SubscriptionRequest
            {
                type = "channel.chat.message",
                version = "1",

                condition =
                    new SubscriptionCondition
                    {
                        broadcaster_user_id =
                            twitchOAuthManager.UserId,

                        user_id =
                            twitchOAuthManager.UserId
                    },

                transport =
                    new SubscriptionTransport
                    {
                        method = "websocket",
                        session_id =
                            currentSessionId
                    }
            };

        string json =
            JsonUtility.ToJson(subscription);

        Log(
            $"Creating chat subscription: {json}"
        );

        using (UnityWebRequest request =
               new UnityWebRequest(
                   SubscriptionEndpoint,
                   "POST"))
        {
            byte[] body =
                Encoding.UTF8.GetBytes(json);

            request.uploadHandler =
                new UploadHandlerRaw(body);

            request.downloadHandler =
                new DownloadHandlerBuffer();

            request.SetRequestHeader(
                "Authorization",
                "Bearer " +
                twitchOAuthManager.AccessToken
            );

            request.SetRequestHeader(
                "Client-Id",
                GetClientId()
            );

            request.SetRequestHeader(
                "Content-Type",
                "application/json"
            );

            yield return request.SendWebRequest();

            if (request.result !=
                UnityWebRequest.Result.Success)
            {
                string response =
                    request.downloadHandler != null
                        ? request.downloadHandler.text
                        : "";

                ReportError(
                    $"EventSub subscription failed " +
                    $"({request.responseCode}): " +
                    response
                );

                yield break;
            }

            Log(
                "SUCCESS: channel.chat.message subscription created."
            );
        }
    }

    private string GetClientId()
    {
        return twitchOAuthManager.ClientId;
    }

    public void Disconnect()
    {
        shouldReconnect = false;
        reconnectUrl = null;

        if (webSocket == null)
            return;

        StartCoroutine(
            CloseWebSocket()
        );
    }

    private IEnumerator CloseWebSocket()
    {
        if (webSocket != null)
        {
            var closeTask =
                webSocket.Close();

            while (!closeTask.IsCompleted)
                yield return null;

            webSocket = null;
        }

        currentSessionId = null;
        isConnecting = false;
    }

    private void Update()
    {
#if !UNITY_WEBGL || UNITY_EDITOR
        if (webSocket != null)
        {
            webSocket.DispatchMessageQueue();
        }
#endif
    }

    private void OnDestroy()
    {
        shouldReconnect = false;

        if (webSocket != null)
        {
            webSocket.Close();
        }
    }

    private void ReportError(string message)
    {
        Debug.LogError(
            "[TwitchEventSubClient] " +
            message
        );

        OnError?.Invoke(message);
    }

    private void Log(string message)
    {
        if (!enableDebugLogs)
            return;

        Debug.Log(
            "[TwitchEventSubClient] " +
            message
        );
    }
}