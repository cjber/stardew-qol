using System;
using System.Linq;

namespace StardewQol.Core;

/// <summary>Parses <c>reminder_add</c> arguments: <c>&lt;season&gt; &lt;day&gt; [y&lt;year&gt;] [every &lt;days&gt;] &lt;text&gt;</c>, or <c>in &lt;days&gt;</c> in place of season and day.</summary>
public static class AddCommand
{
    public sealed record Parsed(GameDate Start, int RepeatEveryDays, string Text);

    /// <summary>Parses the arguments relative to <paramref name="today"/>, or returns why they were rejected.</summary>
    public static AddCommandError? TryParse(string[] args, GameDate today, out Parsed? parsed)
    {
        parsed = null;
        int i = 0;
        GameDate start;

        if (args.Length >= 2 && args[0].Equals("in", StringComparison.OrdinalIgnoreCase))
        {
            if (!int.TryParse(args[1], out int inDays) || inDays < 0 || inDays > GameDate.MaxYear * GameDate.DaysPerYear)
                return new AddCommandError(AddCommandErrorCode.BadInDays, args[1]);
            start = today.AddDays(inDays);
            i = 2;
        }
        else
        {
            if (args.Length < 2)
                return new AddCommandError(AddCommandErrorCode.NeedSeasonAndDay);
            int season = GameDate.ParseSeason(args[0]);
            if (season < 0)
                return new AddCommandError(AddCommandErrorCode.BadSeason, args[0]);
            if (!int.TryParse(args[1], out int day) || day < 1 || day > GameDate.DaysPerSeason)
                return new AddCommandError(AddCommandErrorCode.BadDay, args[1]);
            i = 2;

            if (i < args.Length && args[i].Length > 1 && (args[i][0] == 'y' || args[i][0] == 'Y') && int.TryParse(args[i][1..], out int year))
            {
                if (year < 1 || year > GameDate.MaxYear)
                    return new AddCommandError(AddCommandErrorCode.BadYear);
                start = new GameDate(year, season, day);
                i++;
            }
            else
            {
                start = new GameDate(today.Year, season, day);
                if (start < today)
                    start = new GameDate(today.Year + 1, season, day);
            }
        }

        int repeat = 0;
        if (i < args.Length && args[i].Equals("every", StringComparison.OrdinalIgnoreCase))
        {
            if (i + 1 >= args.Length || !int.TryParse(args[i + 1], out repeat) || repeat < 1)
                return new AddCommandError(AddCommandErrorCode.BadEvery);
            i += 2;
        }

        string text = string.Join(" ", args.Skip(i)).Trim();
        if (text.Length == 0)
            return new AddCommandError(AddCommandErrorCode.MissingText);

        parsed = new Parsed(start, repeat, text);
        return null;
    }
}

public enum AddCommandErrorCode
{
    NeedSeasonAndDay,
    BadSeason,
    BadDay,
    BadYear,
    BadInDays,
    BadEvery,
    MissingText,
}

/// <summary>Why <c>reminder_add</c> arguments were rejected, with the value to show in the message.</summary>
public sealed record AddCommandError(AddCommandErrorCode Code, string? Argument = null);
