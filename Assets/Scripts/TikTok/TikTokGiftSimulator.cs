using UnityEngine;

public class TikTokGiftSimulator : MonoBehaviour
{
    [Header("Follow Engine")]
    [SerializeField] private FollowInteractionEngine followInteractionEngine;

    [Header("References")]
    [SerializeField] private GiftReceiver giftReceiver;
    [SerializeField] private TikTokLiveBridge tikTokLiveBridge;
    [SerializeField] private IdleInteractionEngine idleInteractionEngine;

    [Header("Character")]
    [SerializeField] private CharacterEngine characterEngine;

    [Header("Live Events")]
    [SerializeField] private LiveEventRouter liveEventRouter;

    private string[] usernames =
    {
        "SuperMegaGamerBrasil456",
        "viewer_demo",
        "MariaBR",
        "SuperMegaGamerBrasil123",
        "PedroGames",
        "SuperMegaGamerBrasil999"
    };

    private int usernameIndex = 0;


    private void Update()
    {
        if (tikTokLiveBridge == null)
            return;

        if (!tikTokLiveBridge.IsTikTokEnabled)
            return;

        // =====================================================
        // SINGLE GIFTS
        // =====================================================

        if (Input.GetKeyDown(KeyCode.Alpha1))
            SimulateGift(5655, 1);

        if (Input.GetKeyDown(KeyCode.Alpha2))
            SimulateGift(5269, 1);

        if (Input.GetKeyDown(KeyCode.Alpha3))
            SimulateGift(5487, 1);

        if (Input.GetKeyDown(KeyCode.Alpha4))
            SimulateGift(167001, 1);

        if (Input.GetKeyDown(KeyCode.Alpha5))
            SimulateGift(6560, 1);

        if (Input.GetKeyDown(KeyCode.Alpha6))
            SimulateGift(9947, 1);

        if (Input.GetKeyDown(KeyCode.Alpha7))
            SimulateGift(5879, 1);

        if (Input.GetKeyDown(KeyCode.Alpha8))
            SimulateGift(17490, 1);

        // =====================================================
        // COMMENT STRONG ATTACK
        // =====================================================

        if (Input.GetKeyDown(KeyCode.E))
        {
            string command =
                characterEngine.GetCharacterCommand(
                    FighterSide.Left
                );

            SimulateLikeBattleComment(
                command,
                "viewer_demo"
            );
        }

        if (Input.GetKeyDown(KeyCode.D))
        {
            string command =
                characterEngine.GetCharacterCommand(
                    FighterSide.Right
                );

            SimulateLikeBattleComment(
                command,
                "viewer_demo"
            );
        }

        // =====================================================
        // QUANTITY TESTS→ Team L
        // =====================================================

        // Q = 10 Roses
        // Q = 10 Roses → Team L
        if (Input.GetKeyDown(KeyCode.U))
            SimulateGift(5655, 10);

        // W = 100 Roses → Team L
        if (Input.GetKeyDown(KeyCode.I))
            SimulateGift(5655, 100);

        // Q = Attack
        // Q = Attack → Team L
        if (Input.GetKeyDown(KeyCode.O))
            SimulateGift(5487, 10);

        // W = Attack → Team L
        if (Input.GetKeyDown(KeyCode.P))
            SimulateGift(5487, 100);

        // =====================================================
        // QUANTITY TESTS → Team B
        // =====================================================

        // E = 10 TikTok → Team B
        if (Input.GetKeyDown(KeyCode.H))
            SimulateGift(5269, 10);

        // R = 100 TikTok → Team B
        if (Input.GetKeyDown(KeyCode.J))
            SimulateGift(5269, 100);

        // E = Attack → Team B
        if (Input.GetKeyDown(KeyCode.K))
            SimulateGift(167001, 10);

        // R = Attack → Team B
        if (Input.GetKeyDown(KeyCode.L))
            SimulateGift(167001, 100);

        // =====================================================
        // FOLLOW / HEART ME TESTS
        // =====================================================

        // H = Heart Me
        if (Input.GetKeyDown(KeyCode.N))
            SimulateHeartMe();

        // J = New Follower
        if (Input.GetKeyDown(KeyCode.M))
            SimulateNewFollower();

        // =====================================================
        // LIKE BATTLE TEAM COMMANDS
        // =====================================================

        // =====================================================
        // LIKE TESTS
        // =====================================================

        // Z = 1 Like
        if (Input.GetKeyDown(KeyCode.C))
            SimulateLike(1, "viewer_demo");

        // X = 100 Likes
        if (Input.GetKeyDown(KeyCode.V))
            SimulateLike(150, "viewer_demo");
    }
    private void SimulateLikeBattleComment(
    string message,
    string username)
    {
        if (tikTokLiveBridge == null)
        {
            Debug.LogError(
                "TikTokGiftSimulator → " +
                "TikTokLiveBridge is not assigned."
            );

            return;
        }

        if (idleInteractionEngine != null)
            idleInteractionEngine.NotifyActivity();

        Debug.Log(
            $"SIMULATED TIKTOK COMMENT | " +
            $"USER={username} | " +
            $"MESSAGE={message}"
        );

        tikTokLiveBridge.SimulateTikTokComment(
            message,
            username,
            1
        );
    }

    private void SimulateLike(int amount, string username)
    {
        if (tikTokLiveBridge == null)
        {
            Debug.LogError(
                "TikTokGiftSimulator → " +
                "TikTokLiveBridge is not assigned."
            );

            return;
        }

        if (idleInteractionEngine != null)
            idleInteractionEngine.NotifyActivity();

        Debug.Log(
            $"SIMULATED TIKTOK LIKE | " +
            $"USER={username} | " +
            $"AMOUNT={amount}"
        );

        tikTokLiveBridge.SimulateTikTokLike(
            username,
            amount
        );
    }

    private void SimulateHeartMe()
    {
        if (followInteractionEngine == null)
        {
            Debug.LogError(
                "TikTokGiftSimulator → FollowInteractionEngine is not assigned."
            );

            return;
        }

        if (idleInteractionEngine != null)
            idleInteractionEngine.NotifyActivity();

        string username = GetNextUsername();

        Debug.Log(
            $"SIMULATED HEART ME | USER={username}"
        );

        followInteractionEngine.AddHeartMe(username);
    }


    private void SimulateNewFollower()
    {
        if (followInteractionEngine == null)
        {
            Debug.LogError(
                "TikTokGiftSimulator → FollowInteractionEngine is not assigned."
            );

            return;
        }
        if (idleInteractionEngine != null)
            idleInteractionEngine.NotifyActivity();


        string username = GetNextUsername();

        Debug.Log(
            $"SIMULATED NEW FOLLOWER | USER={username}"
        );

        followInteractionEngine.AddNewFollower(username);
    }

    // =========================================================
    // SIMULATE
    // =========================================================

    private void SimulateGift(
    long tiktokGiftId,
    int amount)
    {
        if (tikTokLiveBridge == null)
        {
            Debug.LogError(
                "TikTokGiftSimulator → " +
                "TikTokLiveBridge is not assigned."
            );

            return;
        }

        if (idleInteractionEngine != null)
            idleInteractionEngine.NotifyActivity();

        string username = GetNextUsername();

        tikTokLiveBridge.SimulateTikTokGift(
            tiktokGiftId,
            username,
            amount
        );
    }


    // =========================================================
    // USERNAME
    // =========================================================

    private string GetNextUsername()
    {
        if (usernames == null ||
            usernames.Length == 0)
        {
            return "Viewer";
        }

        string username =
            usernames[usernameIndex];

        usernameIndex++;

        if (usernameIndex >= usernames.Length)
            usernameIndex = 0;

        return username;
    }
}