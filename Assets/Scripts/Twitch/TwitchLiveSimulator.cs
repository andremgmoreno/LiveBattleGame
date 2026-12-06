using UnityEngine;

public class TwitchLiveSimulator : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private TwitchLiveBridge twitchLiveBridge;
    [SerializeField] private CharacterEngine characterEngine;

    [Header("Simulator User")]
    [SerializeField] private string testUsername = "twitch_user";

    private void Update()
    {
        if (twitchLiveBridge == null)
            return;

        if (!twitchLiveBridge.IsEnabled)
            return;

        // =====================================================
        // CHAT NORMAL
        // F1
        // =====================================================

        if (Input.GetKeyDown(KeyCode.F1))
        {
            twitchLiveBridge.SimulateTwitchChat(
                testUsername,
                "Olá pessoal!"
            );
        }

        // =====================================================
        // FOLLOW
        // F2
        // =====================================================

        if (Input.GetKeyDown(KeyCode.F2))
        {
            twitchLiveBridge.SimulateTwitchFollow(
                "twitch_follower"
            );
        }

        // =====================================================
        // CHEER / BITS
        // F3
        // =====================================================

        if (Input.GetKeyDown(KeyCode.F3))
        {
            twitchLiveBridge.SimulateTwitchCheer(
                "twitch_cheerer",
                100,
                "Boa sorte na batalha!"
            );
        }

        // =====================================================
        // SUBSCRIPTION
        // F4
        // =====================================================

        if (Input.GetKeyDown(KeyCode.F4))
        {
            twitchLiveBridge.SimulateTwitchSubscription(
                "twitch_subscriber"
            );
        }

        // =====================================================
        // LEFT PLAYER
        // =====================================================

        // F5 = Strong Attack
        if (Input.GetKeyDown(KeyCode.F5))
        {
            SimulateCharacterComment(
                FighterSide.Left
            );
        }

        // F6 = Fatality
        if (Input.GetKeyDown(KeyCode.F6))
        {
            SimulateHeroComment(
                FighterSide.Left
            );
        }

        // F7 = Ultimate
        if (Input.GetKeyDown(KeyCode.F7))
        {
            SimulateUltimateComment(
                FighterSide.Left
            );
        }

        // =====================================================
        // RIGHT PLAYER
        // =====================================================

        // F8 = Strong Attack
        if (Input.GetKeyDown(KeyCode.F8))
        {
            SimulateCharacterComment(
                FighterSide.Right
            );
        }

        // F9 = Fatality
        if (Input.GetKeyDown(KeyCode.F9))
        {
            SimulateHeroComment(
                FighterSide.Right
            );
        }

        // F10 = Ultimate
        if (Input.GetKeyDown(KeyCode.F10))
        {
            SimulateUltimateComment(
                FighterSide.Right
            );
        }

        // =====================================================
        // EXTRA REACTION TEST
        // F12
        // =====================================================

        if (Input.GetKeyDown(KeyCode.F12))
        {
            twitchLiveBridge.SimulateTwitchReaction(
                testUsername,
                100
            );
        }

        // =====================================================
        // SIMULATED POWER / GIFT EVENTS
        // =====================================================

        // 1 = Star
        if (Input.GetKeyDown(KeyCode.Alpha1))
        {
            twitchLiveBridge.SimulateTwitchGift(
                "twitch_gifter",
                "twitch_star",
                1
            );
        }

        // 2 = 100
        if (Input.GetKeyDown(KeyCode.Alpha2))
        {
            twitchLiveBridge.SimulateTwitchGift(
                "twitch_gifter",
                "twitch_100",
                1
            );
        }

        // 3 = Gold Coin
        if (Input.GetKeyDown(KeyCode.Alpha3))
        {
            twitchLiveBridge.SimulateTwitchGift(
                "twitch_gifter",
                "twitch_gold_coin",
                1
            );
        }

        // 4 = Thumbs Up
        if (Input.GetKeyDown(KeyCode.Alpha4))
        {
            twitchLiveBridge.SimulateTwitchGift(
                "twitch_gifter",
                "twitch_thumbs_up",
                1
            );
        }
    }

    // =========================================================
    // CHARACTER COMMAND
    // =========================================================

    private void SimulateCharacterComment(
        FighterSide side)
    {
        string command =
            GetCharacterCommand(side);

        if (string.IsNullOrWhiteSpace(command))
        {
            Debug.LogWarning(
                $"TwitchLiveSimulator: " +
                $"No character command for {side}."
            );

            return;
        }

        Debug.Log(
            $"SIMULATED TWITCH CHAT → " +
            $"@{testUsername}: {command}"
        );

        twitchLiveBridge.SimulateTwitchChat(
            testUsername,
            command
        );
    }

    // =========================================================
    // HERO / FATALITY COMMENT
    // =========================================================

    private void SimulateHeroComment(
        FighterSide side)
    {
        string command =
            GetCharacterCommand(side);

        if (string.IsNullOrWhiteSpace(command))
        {
            Debug.LogWarning(
                $"TwitchLiveSimulator: " +
                $"No character command for {side}."
            );

            return;
        }

        string chatCommand =
            "!heroi" + command;

        Debug.Log(
            $"SIMULATED TWITCH CHAT → " +
            $"@{testUsername}: {chatCommand}"
        );

        twitchLiveBridge.SimulateTwitchChat(
            testUsername,
            chatCommand
        );
    }

    // =========================================================
    // ULTIMATE COMMENT
    // =========================================================

    private void SimulateUltimateComment(
        FighterSide side)
    {
        string command =
            GetCharacterCommand(side);

        if (string.IsNullOrWhiteSpace(command))
        {
            Debug.LogWarning(
                $"TwitchLiveSimulator: " +
                $"No character command for {side}."
            );

            return;
        }

        string chatCommand =
            "!ultimate" + command;

        Debug.Log(
            $"SIMULATED TWITCH CHAT → " +
            $"@{testUsername}: {chatCommand}"
        );

        twitchLiveBridge.SimulateTwitchChat(
            testUsername,
            chatCommand
        );
    }

    // =========================================================
    // GET CURRENT CHARACTER COMMAND
    // =========================================================

    private string GetCharacterCommand(
        FighterSide side)
    {
        if (characterEngine == null)
        {
            Debug.LogWarning(
                "TwitchLiveSimulator: " +
                "CharacterEngine is not assigned."
            );

            return null;
        }

        return characterEngine
            .GetCharacterCommand(side)?
            .Trim();
    }
}