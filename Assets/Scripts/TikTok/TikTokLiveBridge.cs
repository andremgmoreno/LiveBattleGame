using System.Reflection;
using TikTokLiveSharp.Client;
using TikTokLiveSharp.Events;
using TikTokLiveSharp.Events.Objects;
using TikTokLiveUnity;
using Unity.VisualScripting;
using UnityEngine;

public class TikTokLiveBridge : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private GiftReceiver giftReceiver;
    [SerializeField] private TikTokGiftCatalog giftCatalog;
    [SerializeField] private BattleController battleController;
    [SerializeField] private FollowInteractionEngine followInteractionEngine;
    [SerializeField] private LikeBattleEngine likeBattleEngine;
    [SerializeField] private TeamSelectionFloatingEngine teamSelectionFloatingEngine;
    [SerializeField] private IdleInteractionEngine idleInteractionEngine;
    [SerializeField] private CharacterEngine characterEngine;
    [SerializeField] private LiveEventRouter liveEventRouter;

    private TikTokLiveManager manager;

    public bool IsTikTokEnabled
    {
        get
        {
            if (manager == null)
                return false;

            FieldInfo field =
                typeof(TikTokLiveManager).GetField(
                    "autoConnect",
                    BindingFlags.Instance |
                    BindingFlags.NonPublic
                );

            if (field == null)
                return false;

            return (bool)field.GetValue(manager);
        }
    }

    private void Start()
    {
        manager = TikTokLiveManager.Instance;

        if (manager == null)
        {
            Debug.LogError(
                "TikTokLiveBridge: TikTokLiveManager not found."
            );
            return;
        }

        if (!IsTikTokEnabled)
        {
            Debug.Log(
                "TikTokLiveBridge: Auto Connect disabled."
            );
            return;
        }

        manager.OnGift += OnGift;
        manager.OnChatMessage += OnChat;
        manager.OnFollow += OnFollow;
        manager.OnLike += OnLike;

        Debug.Log("TikTokLiveBridge: Gift event connected.");
    }

    private void OnDestroy()
    {
        if (manager != null)
        {
            manager.OnGift -= OnGift;
            manager.OnChatMessage -= OnChat;
            manager.OnFollow -= OnFollow;
            manager.OnLike -= OnLike;
        }
    }
    public void SimulateTikTokComment(
    string message,
    string username,
    int amount = 1)
    {
        Debug.Log(
            $"SIMULATED TIKTOK COMMENT | " +
            $"USER={username} | " +
            $"MESSAGE={message}"
        );

        string normalized =
            message.Trim().ToLowerInvariant();

        for (int i = 0; i < amount; i++)
        {
            // =====================================================
            // LIVE EVENT ROUTER
            // =====================================================

            liveEventRouter?.Publish(
                new LiveEvent(
                    LivePlatform.TikTok,
                    LiveEventType.Chat,
                    username,
                    normalized
                )
            );

            // =====================================================
            // CHARACTER COMMAND
            // =====================================================

            if (!TryGetCommandSide(
                    normalized,
                    out FighterSide selectedSide))
            {
                Debug.Log(
                    $"SIMULATED COMMENT IGNORED → " +
                    $"NO CHARACTER COMMAND MATCH → {normalized}"
                );

                continue;
            }

            // =====================================================
            // STRONG ATTACK
            // =====================================================

            if (battleController != null)
            {
                battleController.QueueStrongAttack(
                    selectedSide,
                    username
                );
            }

            // =====================================================
            // LIKE BATTLE TEAM COMMAND
            // =====================================================

            string leftCommand =
                characterEngine.GetCharacterCommand(
                    FighterSide.Left
                );

            string rightCommand =
                characterEngine.GetCharacterCommand(
                    FighterSide.Right
                );

            if (likeBattleEngine != null)
            {
                likeBattleEngine.ProcessComment(
                    normalized,
                    username,
                    leftCommand,
                    rightCommand
                );
            }

            // =====================================================
            // TEAM SELECTION FLOATING
            // =====================================================

            if (teamSelectionFloatingEngine != null)
            {
                LikeBattleEngine.Team team =
                    selectedSide == FighterSide.Left
                        ? LikeBattleEngine.Team.TeamLeft
                        : LikeBattleEngine.Team.TeamRight;

                teamSelectionFloatingEngine.ShowTeamSelection(
                    team,
                    username
                );
            }
        }
    }

    private bool TryGetCommandSide(
    string message,
    out FighterSide side)
    {
        side = FighterSide.None;

        if (characterEngine == null)
            return false;

        string normalized =
            message.Trim().ToLowerInvariant();

        string leftCommand =
            characterEngine
                .GetCharacterCommand(FighterSide.Left)
                .Trim()
                .ToLowerInvariant();

        string rightCommand =
            characterEngine
                .GetCharacterCommand(FighterSide.Right)
                .Trim()
                .ToLowerInvariant();

        if (!string.IsNullOrEmpty(leftCommand) &&
            normalized == leftCommand)
        {
            side = FighterSide.Left;
            return true;
        }

        if (!string.IsNullOrEmpty(rightCommand) &&
            normalized == rightCommand)
        {
            side = FighterSide.Right;
            return true;
        }

        return false;
    }

    public void SimulateTikTokLike(
    string username,
    int amount)
    {
        if (amount <= 0)
            return;

        Debug.Log(
            $"SIMULATED TIKTOK LIKE → " +
            $"USER=@{username} → " +
            $"AMOUNT={amount}"
        );

        // =====================================================
        // LIVE EVENT ROUTER
        // =====================================================

        liveEventRouter?.Publish(
            new LiveEvent(
                LivePlatform.TikTok,
                LiveEventType.Like,
                username,
                amount: amount
            )
        );

        // =====================================================
        // EXISTING GAME FLOW
        // =====================================================

        if (likeBattleEngine != null)
        {
            likeBattleEngine.AddLikes(
                amount,
                username
            );
        }
    }
    private void OnFollow(
        TikTokLiveClient sender,
        Follow follow)
    {
        if (idleInteractionEngine != null)
            idleInteractionEngine.NotifyActivity();

        string username = follow.User.UniqueId;

        liveEventRouter?.Publish(
            new LiveEvent(
                LivePlatform.TikTok,
                LiveEventType.Follow,
                username
            )
        );

        if (followInteractionEngine != null)
        {
            followInteractionEngine.AddNewFollower(username);
        }

        Debug.Log(
            $"NEW FOLLOWER → @{username}"
        );
    }

    private void OnChat(
     TikTokLiveClient sender,
     Chat chat)
    {
        Debug.Log(
            $"🔥 RAW TIKTOK CHAT RECEIVED → " +
            $"USER=@{chat?.Sender?.UniqueId} | " +
            $"MESSAGE=[{chat?.Message}]"
        );

        if (idleInteractionEngine != null)
            idleInteractionEngine.NotifyActivity();

        string message =
            chat.Message.Trim().ToLowerInvariant();

        string username =
            chat.Sender.UniqueId;

        // =========================================================
        // LIVE EVENT ROUTER
        // =========================================================

        liveEventRouter?.Publish(
            new LiveEvent(
                LivePlatform.TikTok,
                LiveEventType.Chat,
                username,
                message
            )
        );

        // =========================================================
        // EXISTING L / B STRONG ATTACK
        // =========================================================

        if (battleController != null &&
            TryGetCommandSide(
                message,
                out FighterSide attackSide))
        {
            battleController.QueueStrongAttack(
                attackSide,
                username
            );
        }

        // =========================================================
        // LIKE BATTLE TEAM COMMANDS
        // =========================================================

        if (TryGetCommandSide(
            message,
            out FighterSide selectedSide))
        {
            string leftCommand =
                characterEngine.GetCharacterCommand(
                    FighterSide.Left
                );

            string rightCommand =
                characterEngine.GetCharacterCommand(
                    FighterSide.Right
                );

            if (likeBattleEngine != null)
            {
                likeBattleEngine.ProcessComment(
                    message,
                    username,
                    leftCommand,
                    rightCommand
                );
            }

            if (teamSelectionFloatingEngine != null)
            {
                LikeBattleEngine.Team team =
                    selectedSide == FighterSide.Left
                        ? LikeBattleEngine.Team.TeamLeft
                        : LikeBattleEngine.Team.TeamRight;

                teamSelectionFloatingEngine.ShowTeamSelection(
                    team,
                    username
                );
            }
        }
    }

    private void OnLike(
    TikTokLiveClient sender,
    Like like)
    {
        if (idleInteractionEngine != null)
            idleInteractionEngine.NotifyActivity();

        string username =
            like.Sender.UniqueId;

        int amount =
            (int)like.Count;

        liveEventRouter?.Publish(
            new LiveEvent(
                LivePlatform.TikTok,
                LiveEventType.Like,
                username,
                amount: amount
            )
        );

        Debug.Log(
            $"TIKTOK LIKE → " +
            $"USER=@{username} → " +
            $"AMOUNT={amount}"
        );

        if (likeBattleEngine != null)
        {
            likeBattleEngine.AddLikes(
                amount,
                username
            );
        }
    }

    private void OnGift(TikTokLiveClient sender, TikTokGift gift)
    {
        if (idleInteractionEngine != null)
            idleInteractionEngine.NotifyActivity();

        string giftName = gift.Gift.Name.ToLowerInvariant();

        // =========================================================
        // HEART ME
        // =========================================================

        if (giftName.Equals(
            "heart me",
            System.StringComparison.OrdinalIgnoreCase))
        {
            if (followInteractionEngine != null)
            {
                followInteractionEngine.AddHeartMe(
                    gift.Sender.UniqueId
                );
            }

            Debug.Log(
                $"HEART ME → @{gift.Sender.UniqueId}"
            );

            return;
        }

        // =========================================================
        // NORMAL GIFTS
        // =========================================================

        long tiktokGiftId = gift.Gift.Id;

        if (giftCatalog == null)
        {
            Debug.LogError(
                "TikTokLiveBridge: Gift Catalog is not assigned."
            );
            return;
        }

        if (!giftCatalog.TryGetGift(
            tiktokGiftId,
            out TikTokGiftCatalogEntry catalogGift))
        {
            Debug.LogWarning(
                $"TikTok gift not found in catalog: " +
                $"{gift.Gift.Name} ({tiktokGiftId})"
            );

            return;
        }

        // =========================================================
        // STREAK / NORMAL
        // =========================================================

        if (gift.StreakFinished)
        {
            // Normal gift OR streak already finished
            ProcessGift(gift, catalogGift);
        }
        else
        {
            // Streak is still running.
            // Wait for the final amount.
            gift.OnStreakFinished += (finishedGift, finalAmount) =>
            {
                Debug.Log(
                    $"TIKTOK STREAK FINISHED | " +
                    $"NAME: {catalogGift.name} | " +
                    $"USER: @{finishedGift.Sender.UniqueId} | " +
                    $"AMOUNT: {finalAmount}"
                );

                ProcessGift(finishedGift, catalogGift);
            };
        }
    }
    private void ProcessGift(
     TikTokGift gift,
     TikTokGiftCatalogEntry catalogGift)
    {
        string username =
            gift.Sender.UniqueId;

        int amount =
            (int)gift.Amount;

        Debug.Log(
            $"TIKTOK GIFT | " +
            $"ID: {catalogGift.tiktokId} | " +
            $"NAME: {catalogGift.name} | " +
            $"GAME ID: {catalogGift.gameGiftId} | " +
            $"USER: @{username} | " +
            $"AMOUNT: {amount}"
        );

        if (string.IsNullOrEmpty(
            catalogGift.gameGiftId))
        {
            Debug.LogWarning(
                $"No Game Gift ID configured for: " +
                $"{catalogGift.name}"
            );

            return;
        }

        // =========================================================
        // LIVE EVENT ROUTER
        // =========================================================

        liveEventRouter?.Publish(
            new LiveEvent(
                LivePlatform.TikTok,
                LiveEventType.Gift,
                username,
                giftId: catalogGift.gameGiftId,
                amount: amount
            )
        );

        // =========================================================
        // EXISTING GAME FLOW
        // =========================================================

        if (giftReceiver == null)
        {
            Debug.LogError(
                "TikTokLiveBridge: GiftReceiver is not assigned."
            );

            return;
        }

        giftReceiver.ReceiveGift(
            catalogGift.gameGiftId,
            username,
            amount
        );
    }

    public void SimulateTikTokGift(
    long tiktokGiftId,
    string username,
    int amount = 1)
    {
        if (giftCatalog == null)
        {
            Debug.LogError(
                "TikTokLiveBridge: Gift Catalog is not assigned."
            );

            return;
        }

        if (!giftCatalog.TryGetGift(
                tiktokGiftId,
                out TikTokGiftCatalogEntry catalogGift))
        {
            Debug.LogWarning(
                $"SIMULATED TikTok gift not found in catalog: " +
                $"{tiktokGiftId}"
            );

            return;
        }

        if (string.IsNullOrEmpty(
            catalogGift.gameGiftId))
        {
            Debug.LogWarning(
                $"No Game Gift ID configured for: " +
                $"{catalogGift.name}"
            );

            return;
        }

        if (giftReceiver == null)
        {
            Debug.LogError(
                "TikTokLiveBridge: GiftReceiver is not assigned."
            );

            return;
        }

        if (amount <= 0)
        {
            Debug.LogWarning(
                $"Invalid simulated gift amount: {amount}"
            );

            return;
        }

        Debug.Log(
            $"SIMULATED TIKTOK GIFT | " +
            $"ID={tiktokGiftId} | " +
            $"NAME={catalogGift.name} | " +
            $"GAME ID={catalogGift.gameGiftId} | " +
            $"USER={username} | " +
            $"AMOUNT={amount}"
        );

        // =====================================================
        // LIVE EVENT ROUTER
        // =====================================================

        liveEventRouter?.Publish(
            new LiveEvent(
                LivePlatform.TikTok,
                LiveEventType.Gift,
                username,
                giftId: catalogGift.gameGiftId,
                amount: amount
            )
        );

        // =====================================================
        // EXISTING GAME FLOW
        // =====================================================

        giftReceiver.ReceiveGift(
            catalogGift.gameGiftId,
            username,
            amount
        );
    }
}