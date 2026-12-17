using System;
using System.Linq;
using System.Text;

namespace StardewQol.Core;

/// <summary>Adds the mod's event commands to a wedding event script from <c>Data/Weddings</c>.</summary>
public static class WeddingGuestScript
{
    /// <summary>Event command that moves the guests to their seats.</summary>
    public const string SeatCommand = "cjber.StardewQol_SeatGuests";

    /// <summary>Event command that makes the guests cheer.</summary>
    public const string CheerCommand = "cjber.StardewQol_CheerGuests";

    /// <summary>The emote guests show when cheering: a heart.</summary>
    public const int CheerEmote = 20;

    /// <summary>The game's token where villager attendees celebrate after the vows.</summary>
    public const string CelebrationToken = "[ContextualWeddingCelebrations]";

    /// <summary>
    /// Insert the seat command right after the script moves to the ceremony location (or as the first
    /// command when it never changes location), and the cheer command where villagers celebrate.
    /// A command that is already present in the script is not added again.
    /// </summary>
    public static string Patch(string script)
    {
        if (string.IsNullOrEmpty(script))
            return script;

        // Fields 0 to 2 are music, viewport and the actors line; commands start at field 3.
        var fields = script.Split('/').ToList();
        if (fields.Count < 3)
            return script;

        if (!script.Contains(SeatCommand, StringComparison.Ordinal))
        {
            int changeLocation = fields.FindIndex(3, f => f.TrimStart().StartsWith("changeLocation ", StringComparison.Ordinal));
            fields.Insert(changeLocation >= 0 ? changeLocation + 1 : 3, SeatCommand);
        }

        string patched = string.Join("/", fields);
        if (!patched.Contains(CheerCommand, StringComparison.Ordinal))
            patched = InsertCheers(patched);

        return patched;
    }

    /// <summary>
    /// Insert the cheer command right after every celebration token. The token expands to zero or more
    /// commands with a trailing slash, so the cheer command needs a trailing slash only when another
    /// command follows it.
    /// </summary>
    private static string InsertCheers(string script)
    {
        var builder = new StringBuilder(script.Length + CheerCommand.Length + 1);
        int start = 0;
        while (true)
        {
            int token = script.IndexOf(CelebrationToken, start, StringComparison.Ordinal);
            if (token < 0)
            {
                builder.Append(script, start, script.Length - start);
                return builder.ToString();
            }

            int after = token + CelebrationToken.Length;
            builder.Append(script, start, after - start);
            builder.Append(CheerCommand);
            if (after < script.Length)
                builder.Append('/');
            start = after;
        }
    }
}