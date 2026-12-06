using System;
using UnityEngine;

public class YouTubeLiveSimulator : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private YouTubeLiveBridge youtubeLiveBridge;
    [SerializeField] private CharacterEngine characterEngine;

    [Header("Simulator User")]
    [SerializeField] private string testUsername = "youtube_user";

    private void Update()
    {
        if (youtubeLiveBridge == null)
            return;

        if (!youtubeLiveBridge.IsYouTubeEnabled)
            return;

        // =====================================================
        // CHAT NORMAL
        // F1
        // =====================================================

        if (Input.GetKeyDown(KeyCode.F1))
        {
            youtubeLiveBridge.SimulateYouTubeChat(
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
            youtubeLiveBridge.SimulateYouTubeFollow(
                "youtube_follower"
            );
        }

        // =====================================================
        // DONATION / SUPER CHAT
        // F3
        // =====================================================

        if (Input.GetKeyDown(KeyCode.F3))
        {
            youtubeLiveBridge.SimulateYouTubeDonation(
                "youtube_donor",
                10,
                "Boa sorte na batalha!"
            );
        }

        // =====================================================
        // SUBSCRIPTION
        // F4
        // =====================================================

        if (Input.GetKeyDown(KeyCode.F4))
        {
            youtubeLiveBridge.SimulateYouTubeSubscription(
                "youtube_member"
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

        if (Input.GetKeyDown(KeyCode.F12))
        {
            youtubeLiveBridge.SimulateYouTubeReaction(
                testUsername,
                100
            );
        }
        // =====================================================
        // REAL GIFT EVENT SIMULATION
        //
        // These simulate actual YouTube Gift events.
        // They are NOT chat commands.
        // =====================================================

        // 1 = Star
        if (Input.GetKeyDown(KeyCode.Alpha1))
        {
            youtubeLiveBridge.SimulateYouTubeGift(
                "youtube_gifter",
                "youtube_star",
                1
            );
        }

        // 2 = 100
        if (Input.GetKeyDown(KeyCode.Alpha2))
        {
            youtubeLiveBridge.SimulateYouTubeGift(
                "youtube_gifter",
                "youtube_100",
                1
            );
        }

        // 3 = Gold Coin
        if (Input.GetKeyDown(KeyCode.Alpha3))
        {
            youtubeLiveBridge.SimulateYouTubeGift(
                "youtube_gifter",
                "youtube_gold_coin",
                1
            );
        }

        // 4 = Thumbs Up
        if (Input.GetKeyDown(KeyCode.Alpha4))
        {
            youtubeLiveBridge.SimulateYouTubeGift(
                "youtube_gifter",
                "youtube_thumbs_up",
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
                $"YouTubeLiveSimulator: " +
                $"No character command for {side}."
            );

            return;
        }

        Debug.Log(
            $"SIMULATED YOUTUBE CHAT → " +
            $"@{testUsername}: {command}"
        );

        youtubeLiveBridge.SimulateYouTubeChat(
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
                $"YouTubeLiveSimulator: " +
                $"No character command for {side}."
            );

            return;
        }

        string chatCommand =
            "!heroi" + command;

        Debug.Log(
            $"SIMULATED YOUTUBE CHAT → " +
            $"@{testUsername}: {chatCommand}"
        );

        youtubeLiveBridge.SimulateYouTubeChat(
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
                $"YouTubeLiveSimulator: " +
                $"No character command for {side}."
            );

            return;
        }

        string chatCommand =
            "!ultimate" + command;

        Debug.Log(
            $"SIMULATED YOUTUBE CHAT → " +
            $"@{testUsername}: {chatCommand}"
        );

        youtubeLiveBridge.SimulateYouTubeChat(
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
                "YouTubeLiveSimulator: " +
                "CharacterEngine is not assigned."
            );

            return null;
        }

        return characterEngine
            .GetCharacterCommand(side)?
            .Trim();
    }
}