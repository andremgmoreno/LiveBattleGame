using System;

/// <summary>
/// Resolves shared chat commands without depending on Unity or gameplay objects.
/// </summary>
public static class LiveChatCommandResolver
{
    public static bool TryResolve(
        string message,
        string leftCommand,
        string rightCommand,
        out FighterSide attackSide,
        out string giftId)
    {
        attackSide = FighterSide.Left;
        giftId = null;

        if (string.IsNullOrWhiteSpace(message))
            return false;

        string command = message.Trim();
        leftCommand = Normalize(leftCommand);
        rightCommand = Normalize(rightCommand);

        if (Matches(command, leftCommand))
        {
            attackSide = FighterSide.Left;
            return true;
        }

        if (Matches(command, rightCommand))
        {
            attackSide = FighterSide.Right;
            return true;
        }

        giftId = ResolveGiftCommand(command, leftCommand, rightCommand);
        return giftId != null;
    }

    private static string ResolveGiftCommand(
        string command,
        string leftCommand,
        string rightCommand)
    {
        if (!string.IsNullOrWhiteSpace(leftCommand) &&
            Matches(command, "!heroi" + leftCommand))
            return "youtube_star";

        if (!string.IsNullOrWhiteSpace(rightCommand) &&
            Matches(command, "!heroi" + rightCommand))
            return "youtube_100";

        if (!string.IsNullOrWhiteSpace(leftCommand) &&
            Matches(command, "!ultimate" + leftCommand))
            return "youtube_gold_coin";

        if (!string.IsNullOrWhiteSpace(rightCommand) &&
            Matches(command, "!ultimate" + rightCommand))
            return "youtube_thumbs_up";

        return null;
    }

    private static string Normalize(string command)
    {
        return string.IsNullOrWhiteSpace(command) ? null : command.Trim();
    }

    private static bool Matches(string value, string expected)
    {
        return !string.IsNullOrWhiteSpace(expected) &&
            value.Equals(expected, StringComparison.OrdinalIgnoreCase);
    }
}
