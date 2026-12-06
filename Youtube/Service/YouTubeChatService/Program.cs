using System.Text.Json;
using Google.Apis.Auth.OAuth2;
using Google.Apis.Services;
using Google.Apis.Util.Store;
using Google.Apis.YouTube.v3;
using Grpc.Core;
using Grpc.Net.Client;
using Youtube.Api.V3;


internal class Program
{
    private static async Task Main(string[] args)
    {
        bool autoConnect =
            args.Any(arg =>
                string.Equals(
                    arg,
                    "--auto",
                    StringComparison.OrdinalIgnoreCase
                )
            );

        Console.WriteLine("YouTube Chat Service");
        Console.WriteLine("--------------------");
        Console.WriteLine(
            autoConnect
                ? "Mode: AUTO CONNECT"
                : "Mode: INTERACTIVE"
        );
        Console.WriteLine();

        UserCredential credential =
            await AuthorizeAsync();

        Console.WriteLine("OAuth successful!");
        Console.WriteLine();

        var youtube =
            new YouTubeService(
                new BaseClientService.Initializer
                {
                    HttpClientInitializer = credential,
                    ApplicationName = "LiveBattleGame YouTube"
                });

        Console.WriteLine("Connected to YouTube API.");
        Console.WriteLine();

        using var serviceCancellationSource =
            new CancellationTokenSource();

        Console.CancelKeyPress += (_, eventArgs) =>
        {
            Console.WriteLine();
            Console.WriteLine(
                "Stopping YouTube chat service..."
            );

            eventArgs.Cancel = true;

            serviceCancellationSource.Cancel();
        };

        while (
            !serviceCancellationSource.Token
                .IsCancellationRequested)
        {
            string? choice;

            if (autoConnect)
            {
                choice = "1";

                Console.WriteLine();
                Console.WriteLine(
                    "AUTO CONNECT → YouTube Live"
                );
            }
            else
            {
                Console.WriteLine();
                Console.WriteLine("==============================");
                Console.WriteLine("YouTube Live Service");
                Console.WriteLine("==============================");
                Console.WriteLine();
                Console.WriteLine("[1] Connect to YouTube Live");
                Console.WriteLine("[2] Exit");
                Console.WriteLine();
                Console.Write("Choose: ");

                choice = Console.ReadLine();
            }

            if (
                serviceCancellationSource.Token
                    .IsCancellationRequested)
            {
                break;
            }

            // =============================================
            // EXIT
            // =============================================

            if (choice == "2")
            {
                break;
            }

            // =============================================
            // INVALID OPTION
            // =============================================

            if (choice != "1")
            {
                Console.WriteLine();
                Console.WriteLine(
                    "Invalid option."
                );

                continue;
            }

            // =============================================
            // CONNECT
            // =============================================

            try
            {
                Console.WriteLine();
                Console.WriteLine(
                    "Searching for active YouTube live..."
                );

                string? liveChatId =
                    await FindActiveLiveChatIdAsync(
                        youtube
                    );

                // =============================================
                // NO LIVE
                // =============================================

                if (
                    string.IsNullOrWhiteSpace(liveChatId))
                {
                    Console.WriteLine();
                    Console.WriteLine(
                        "No active YouTube live found."
                    );

                    if (autoConnect)
                    {
                        Console.WriteLine(
                            "AUTO CONNECT → No live found. Retrying in 60 seconds..."
                        );

                        await Task.Delay(
                            TimeSpan.FromSeconds(60),
                            serviceCancellationSource.Token
                        );

                        continue;
                    }

                    Console.WriteLine();
                    Console.WriteLine(
                        "Press ENTER to return to menu..."
                    );

                    Console.ReadLine();

                    continue;
                }

                // =============================================
                // LIVE FOUND
                // =============================================

                Console.WriteLine();
                Console.WriteLine(
                    "=============================="
                );

                Console.WriteLine(
                    "ACTIVE LIVE FOUND"
                );

                Console.WriteLine(
                    "=============================="
                );

                Console.WriteLine(
                    $"Live Chat ID: {liveChatId}"
                );

                Console.WriteLine(
                    "=============================="
                );

                Console.WriteLine();

                // =============================================
                // NEW TOKEN FOR THIS CONNECTION
                // =============================================

                using var connectionCancellationSource =
                    CancellationTokenSource
                        .CreateLinkedTokenSource(
                            serviceCancellationSource.Token
                        );

                CancellationToken connectionToken =
                    connectionCancellationSource.Token;

                // =============================================
                // START CHAT
                // =============================================

                Task chatTask =
                    StreamChatAsync(
                        credential,
                        liveChatId,
                        connectionToken
                    );

                Console.WriteLine();
                Console.WriteLine(
                    "YouTube Live connected."
                );

                if (autoConnect)
                {
                    Console.WriteLine(
                        "AUTO CONNECT → Streaming chat events to Unity."
                    );

                    try
                    {
                        await chatTask;
                    }
                    catch (OperationCanceledException)
                    {
                        // Expected when Unity stops the child process.
                    }

                    break;
                }

                Console.WriteLine();
                Console.WriteLine(
                    "Press ENTER to disconnect."
                );

                // =============================================
                // WAIT FOR USER
                // =============================================

                await Task.Run(
                    () => Console.ReadLine()
                );

                // =============================================
                // DISCONNECT
                // =============================================

                Console.WriteLine();
                Console.WriteLine(
                    "Disconnecting from YouTube Live..."
                );

                connectionCancellationSource.Cancel();

                try
                {
                    await chatTask;
                }
                catch (OperationCanceledException)
                {
                    // Expected when disconnecting.
                }
                catch (Exception ex)
                {
                    Console.WriteLine();
                    Console.WriteLine(
                        $"Connection error: {ex.Message}"
                    );
                }

                Console.WriteLine();
                Console.WriteLine(
                    "Disconnected from YouTube Live."
                );

                Console.WriteLine();
                Console.WriteLine(
                    "Press ENTER to return to menu..."
                );

                Console.ReadLine();
            }
            catch (OperationCanceledException)
            {
                if (
                    serviceCancellationSource.Token
                        .IsCancellationRequested)
                {
                    break;
                }

                Console.WriteLine();
                Console.WriteLine(
                    "Operation cancelled."
                );

                Console.WriteLine();
                Console.WriteLine(
                    "Press ENTER to return to menu..."
                );

                Console.ReadLine();
            }

            catch (Exception ex)
            {
                Console.WriteLine();
                Console.WriteLine(
                    "================================"
                );

                Console.WriteLine(
                    "ERROR"
                );

                Console.WriteLine(
                    "================================"
                );

                Console.WriteLine(
                    ex.Message
                );

                Console.WriteLine();

                Console.WriteLine(
                    "The service is still running."
                );

                Console.WriteLine(
                    "No automatic retry will be performed."
                );

                Console.WriteLine();

                Console.WriteLine(
                    "Press ENTER to return to menu..."
                );

                Console.ReadLine();
            }
        }

        Console.WriteLine();
        Console.WriteLine(
            "YouTube Chat Service stopped."
        );
    }

    // =====================================================
    // OAUTH
    // =====================================================

    private static async Task<UserCredential> AuthorizeAsync()
    {
        using var stream =
            new FileStream(
                "client_secret.json",
                FileMode.Open,
                FileAccess.Read
            );

        string[] scopes =
        {
            YouTubeService.Scope.YoutubeReadonly
        };

        Console.WriteLine(
            "Starting Google OAuth..."
        );

        return await
            GoogleWebAuthorizationBroker.AuthorizeAsync(
                GoogleClientSecrets
                    .FromStream(stream)
                    .Secrets,
                scopes,
                "YouTubeChatUser",
                CancellationToken.None,
                new FileDataStore("token")
            );
    }

    // =====================================================
    // FIND ACTIVE LIVE
    // =====================================================

    private static async Task<string?>
        FindActiveLiveChatIdAsync(
            YouTubeService youtube)
    {
        Console.WriteLine(
            "Searching for active YouTube live..."
        );

        var request =
            youtube.LiveBroadcasts.List(
                "snippet,status"
            );

        request.Mine = true;
        request.MaxResults = 10;

        var response =
            await request.ExecuteAsync();

        Console.WriteLine();

        Console.WriteLine(
            $"Broadcasts found: {response.Items.Count}"
        );

        foreach (var broadcast in response.Items)
        {
            Console.WriteLine();

            Console.WriteLine(
                $"Title: {broadcast.Snippet?.Title}"
            );

            Console.WriteLine(
                $"Broadcast ID: {broadcast.Id}"
            );

            Console.WriteLine(
                $"Life Cycle Status: " +
                $"{broadcast.Status?.LifeCycleStatus}"
            );

            Console.WriteLine(
                $"Live Chat ID: " +
                $"{broadcast.Snippet?.LiveChatId}"
            );
        }

        var activeBroadcast =
            response.Items.FirstOrDefault(
                x =>
                    x.Status?.LifeCycleStatus == "live" &&
                    !string.IsNullOrWhiteSpace(
                        x.Snippet?.LiveChatId
                    )
            );

        return activeBroadcast?.Snippet?.LiveChatId;
    }

    // =====================================================
    // GRPC LIVE CHAT
    // =====================================================

    private static async Task StreamChatAsync(
    UserCredential credential,
    string liveChatId,
    CancellationToken cancellationToken)
    {
        Console.WriteLine(
            "Connecting to YouTube Live Chat via gRPC..."
        );

        using var channel =
            GrpcChannel.ForAddress(
                "https://youtube.googleapis.com:443"
            );

        var client =
            new V3DataLiveChatMessageService
                .V3DataLiveChatMessageServiceClient(
                    channel
                );

        string? nextPageToken = null;

        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                string accessToken =
                    await credential
                        .GetAccessTokenForRequestAsync();

                var metadata =
                    new Metadata
                    {
                    {
                        "authorization",
                        "Bearer " + accessToken
                    }
                    };

                var request =
                    new LiveChatMessageListRequest
                    {
                        LiveChatId = liveChatId
                    };

                request.Part.Add("snippet");
                request.Part.Add("authorDetails");

                if (!string.IsNullOrWhiteSpace(nextPageToken))
                {
                    request.PageToken =
                        nextPageToken;
                }

                Console.WriteLine();
                Console.WriteLine(
                    "gRPC stream connected."
                );

                using AsyncServerStreamingCall<
                    LiveChatMessageListResponse> stream =
                    client.StreamList(
                        request,
                        metadata,
                        cancellationToken:
                            cancellationToken
                    );

                await foreach (
                    LiveChatMessageListResponse response
                    in stream.ResponseStream
                        .ReadAllAsync(cancellationToken))
                {
                    nextPageToken =
                        response.NextPageToken;

                    ProcessResponse(response);
                }
            }
            catch (RpcException ex)
                when (
                    ex.StatusCode ==
                    StatusCode.Cancelled)
            {
                // Expected when Unity stops the service.
                break;
            }
            catch (RpcException ex)
            {
                Console.WriteLine();
                Console.WriteLine(
                    $"gRPC ERROR: {ex.StatusCode}"
                );

                Console.WriteLine(
                    ex.Status.Detail
                );

                // IMPORTANT:
                // Do not reconnect when the error is quota-related.
                if (
                    ex.Status.Detail.Contains(
                        "quota",
                        StringComparison.OrdinalIgnoreCase
                    )
                )
                {
                    Console.WriteLine();
                    Console.WriteLine(
                        "QUOTA ERROR → " +
                        "Stopping YouTube chat service."
                    );

                    break;
                }

                Console.WriteLine();
                Console.WriteLine(
                    "Reconnecting in 3 seconds..."
                );

                try
                {
                    await Task.Delay(
                        TimeSpan.FromSeconds(3),
                        cancellationToken
                    );
                }
                catch (OperationCanceledException)
                {
                    break;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine();
                Console.WriteLine(
                    $"ERROR: {ex.Message}"
                );

                Console.WriteLine();
                Console.WriteLine(
                    "Reconnecting in 3 seconds..."
                );

                try
                {
                    await Task.Delay(
                        TimeSpan.FromSeconds(3),
                        cancellationToken
                    );
                }
                catch (OperationCanceledException)
                {
                    break;
                }
            }
        }

        Console.WriteLine(
            "YouTube chat stream stopped."
        );
    }

    // =====================================================
    // PROCESS RESPONSE
    // =====================================================

    private static void ProcessResponse(
        LiveChatMessageListResponse response)
    {
        foreach (
            LiveChatMessage message
            in response.Items)
        {
            ProcessMessage(message);
        }
    }

    // =====================================================
    // PROCESS MESSAGE
    // =====================================================

    private static void ProcessMessage(
        LiveChatMessage message)
    {
        if (message.Snippet == null)
            return;

        string username =
            message.AuthorDetails?
                .DisplayName
            ?? "youtube_user";

        string type =
            message.Snippet.Type.ToString();

        switch (type)
        {
            // =============================================
            // CHAT
            // =============================================

            case "TextMessageEvent":

                ProcessChat(
                    message,
                    username
                );

                break;

            // =============================================
            // SUPER CHAT
            // =============================================

            case "SuperChatEvent":

                ProcessSuperChat(
                    message,
                    username
                );

                break;

            // =============================================
            // SUPER STICKER
            // =============================================

            case "SuperStickerEvent":

                ProcessSuperSticker(
                    message,
                    username
                );

                break;

            // =============================================
            // MEMBERSHIP
            // =============================================

            case "NewSponsorEvent":

                ProcessSubscription(
                    username
                );

                break;

            // =============================================
            // MEMBERSHIP GIFT
            // =============================================

            case "MembershipGiftingEvent":

                ProcessMembershipGift(
                    message,
                    username
                );

                break;

            // =============================================
            // GIFT MEMBERSHIP RECEIVED
            // =============================================

            case "GiftMembershipReceivedEvent":

                ProcessGiftMembershipReceived(
                    username
                );

                break;

            // =============================================
            // YOUTUBE GIFT
            // =============================================

            case "GiftEvent":

                ProcessGift(
                    message,
                    username
                );

                break;

            default:

                Console.WriteLine(
                    $"YouTube event ignored: {type}"
                );

                break;
        }
    }

    // =====================================================
    // CHAT
    // =====================================================

    private static void ProcessChat(
        LiveChatMessage message,
        string username)
    {
        if (
            message.Snippet
                .TextMessageDetails == null)
        {
            return;
        }

        string text =
            message.Snippet
                .TextMessageDetails
                .MessageText
            ?? string.Empty;

        Console.WriteLine(
            $"CHAT → @{username}: {text}"
        );

        WriteEvent(
            "Chat",
            username,
            text,
            null,
            0
        );
    }

    // =====================================================
    // SUPER CHAT
    // =====================================================

    private static void ProcessSuperChat(
        LiveChatMessage message,
        string username)
    {
        if (
            message.Snippet
                .SuperChatDetails == null)
        {
            return;
        }

        var details =
            message.Snippet
                .SuperChatDetails;

        int amount =
            ConvertMicrosToInt(
                (long)details.AmountMicros
            );

        Console.WriteLine(
            $"SUPER CHAT → " +
            $"@{username} | " +
            $"{details.AmountDisplayString}"
        );

        WriteEvent(
            "Donation",
            username,
            details.UserComment,
            null,
            amount
        );
    }

    // =====================================================
    // SUPER STICKER
    // =====================================================

    private static void ProcessSuperSticker(
        LiveChatMessage message,
        string username)
    {
        if (
            message.Snippet
                .SuperStickerDetails == null)
        {
            return;
        }

        var details =
            message.Snippet
                .SuperStickerDetails;

        int amount =
            ConvertMicrosToInt(
                (long)details.AmountMicros
            );

        Console.WriteLine(
            $"SUPER STICKER → " +
            $"@{username} | " +
            $"{details.AmountDisplayString}"
        );

        WriteEvent(
            "Donation",
            username,
            details.AmountDisplayString,
            null,
            amount
        );
    }

    // =====================================================
    // SUBSCRIPTION
    // =====================================================

    private static void ProcessSubscription(
        string username)
    {
        Console.WriteLine(
            $"MEMBERSHIP → @{username}"
        );

        WriteEvent(
            "Subscription",
            username
        );
    }

    // =====================================================
    // MEMBERSHIP GIFT
    // =====================================================

    private static void ProcessMembershipGift(
        LiveChatMessage message,
        string username)
    {
        if (
            message.Snippet
                .MembershipGiftingDetails == null)
        {
            return;
        }

        int count =
            message.Snippet
                .MembershipGiftingDetails
                .GiftMembershipsCount;

        Console.WriteLine(
            $"MEMBERSHIP GIFT → " +
            $"@{username} | " +
            $"COUNT={count}"
        );

        WriteEvent(
            "Subscription",
            username,
            null,
            null,
            count
        );
    }

    // =====================================================
    // GIFT MEMBERSHIP RECEIVED
    // =====================================================

    private static void ProcessGiftMembershipReceived(
        string username)
    {
        Console.WriteLine(
            $"GIFT MEMBERSHIP RECEIVED → " +
            $"@{username}"
        );

        WriteEvent(
            "Subscription",
            username
        );
    }

    // =====================================================
    // YOUTUBE GIFT
    // =====================================================

    private static void ProcessGift(
        LiveChatMessage message,
        string username)
    {
        if (
            message.Snippet
                .GiftDetails == null)
        {
            return;
        }

        var details =
            message.Snippet
                .GiftDetails;

        int amount =
            details.ComboCount > 0
                ? details.ComboCount
                : 1;

        Console.WriteLine(
            $"GIFT → " +
            $"@{username} | " +
            $"{details.GiftName} | " +
            $"JEWELS={details.JewelsAmount} | " +
            $"COMBO={details.ComboCount}"
        );

        WriteEvent(
            "Gift",
            username,
            details.GiftName,
            details.GiftName,
            amount
        );
    }

    // =====================================================
    // WRITE EVENT
    // =====================================================

    private static void WriteEvent(
        string type,
        string username,
        string? message = null,
        string? giftId = null,
        int amount = 0)
    {
        var liveEvent =
            new
            {
                platform = "YouTube",
                type = type,
                username = username,
                message = message,
                giftId = giftId,
                amount = amount
            };

        string json =
            JsonSerializer.Serialize(
                liveEvent
            );

        // IMPORTANT:
        // Unity YouTubeLiveBridge looks specifically
        // for this prefix.
        Console.WriteLine(
            "EVENT|" + json
        );

        Console.Out.Flush();
    }

    // =====================================================
    // MONEY
    // =====================================================

    private static int ConvertMicrosToInt(
        long micros)
    {
        if (micros <= 0)
            return 0;

        long value =
            micros / 1_000_000L;

        if (value > int.MaxValue)
            return int.MaxValue;

        return (int)value;
    }
}