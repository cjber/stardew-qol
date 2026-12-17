using System.Collections.Generic;

namespace StardewQol.Core;

/// <summary>The repeat choices offered by the menu and the text used to describe them.</summary>
public static class RepeatOptions
{
    /// <summary>Repeat intervals in days; 0 means show once. Matches the choices listed in the README.</summary>
    public static readonly IReadOnlyList<int> Steps = System.Array.AsReadOnly(new[]
    {
        0, 1, 2, 3, 4, 5, 6, 7, 10, 14, 21, 28, 56, 112,
    });

    /// <summary>Translation key for the capitalised choice label in the menu.</summary>
    public static string LabelKey(int days) => days switch
    {
        0 => "repeat.label.once",
        1 => "repeat.label.every_day",
        7 => "repeat.label.every_week",
        28 => "repeat.label.every_season",
        112 => "repeat.label.every_year",
        _ => "repeat.label.every_days",
    };

    /// <summary>Translation key for the lower-case repeat phrase used in schedules.</summary>
    public static string PhraseKey(int days) => days == 1 ? "repeat.phrase.every_day" : "repeat.phrase.every_days";
}
