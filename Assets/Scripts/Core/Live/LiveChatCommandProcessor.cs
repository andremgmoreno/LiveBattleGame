using System;
using UnityEngine;

/// <summary>
/// Translates shared live-chat commands into game actions.
/// Platform bridges remain responsible for receiving and publishing events.
/// </summary>
public static class LiveChatCommandProcessor
{
    public static bool Process(
        string platformName,
        string username,
        string message,
        BattleController battleController,
        CharacterEngine characterEngine,
        LikeBattleEngine likeBattleEngine,
        TeamSelectionFloatingEngine teamSelectionFloatingEngine,
        GiftReceiver giftReceiver,
        Action<string> log)
    {
        if (string.IsNullOrWhiteSpace(message))
            return false;

        if (battleController == null || characterEngine == null)
        {
            Debug.LogError(
                $"[{platformName}] Chat command processing requires " +
                "BattleController and CharacterEngine references."
            );

            return false;
        }

        string command = message.Trim();
        string leftCommand = NormalizeCommand(
            characterEngine.GetCharacterCommand(FighterSide.Left)
        );
        string rightCommand = NormalizeCommand(
            characterEngine.GetCharacterCommand(FighterSide.Right)
        );

        if (string.IsNullOrWhiteSpace(leftCommand) &&
            string.IsNullOrWhiteSpace(rightCommand))
        {
            Debug.LogWarning(
                $"[{platformName}] No character commands are configured."
            );

            return false;
        }

        log?.Invoke(
            $"Chat command from @{username}: '{command}'."
        );

        if (!LiveChatCommandResolver.TryResolve(
            command,
            leftCommand,
            rightCommand,
            out FighterSide attackSide,
            out string giftId))
        {
            log?.Invoke($"Chat command not matched: '{command}'.");
            return false;
        }

        if (giftId == null)
        {
            LikeBattleEngine.Team team = attackSide == FighterSide.Left
                ? LikeBattleEngine.Team.TeamLeft
                : LikeBattleEngine.Team.TeamRight;

            HandleStrongAttack(
                attackSide,
                team,
                command,
                username,
                leftCommand,
                rightCommand,
                battleController,
                likeBattleEngine,
                teamSelectionFloatingEngine,
                log
            );

            return true;
        }

        if (giftReceiver == null)
        {
            Debug.LogError(
                $"[{platformName}] GiftReceiver is not assigned."
            );

            return true;
        }

        giftReceiver.ReceiveGift(giftId, username, 1);
        log?.Invoke($"Command '{command}' triggered gift '{giftId}'.");
        return true;
    }

    private static void HandleStrongAttack(
        FighterSide side,
        LikeBattleEngine.Team team,
        string command,
        string username,
        string leftCommand,
        string rightCommand,
        BattleController battleController,
        LikeBattleEngine likeBattleEngine,
        TeamSelectionFloatingEngine teamSelectionFloatingEngine,
        Action<string> log)
    {
        battleController.QueueStrongAttack(side, username);

        if (likeBattleEngine != null)
        {
            likeBattleEngine.ProcessComment(
                command,
                username,
                leftCommand,
                rightCommand
            );
        }

        if (teamSelectionFloatingEngine != null)
            teamSelectionFloatingEngine.ShowTeamSelection(team, username);

        log?.Invoke($"Strong attack queued for {side} by @{username}.");
    }

    private static string NormalizeCommand(string command)
    {
        return string.IsNullOrWhiteSpace(command)
            ? null
            : command.Trim();
    }

}
