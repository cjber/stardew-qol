using System.Collections.Generic;

namespace StardewQol.Core;

/// <summary>Translation keys used by the wedding guests feature.</summary>
public static class WeddingGuestsText
{
    public const string ConfigCheerName = "wedding.config.cheer.name";
    public const string ConfigCheerTooltip = "wedding.config.cheer.tooltip";
    public const string LogSeatFailed = "wedding.log.seat-failed";
    public const string LogCheerFailed = "wedding.log.cheer-failed";

    public static IReadOnlyList<string> TranslationKeys { get; } = new[]
    {
        ConfigCheerName,
        ConfigCheerTooltip,
        LogSeatFailed,
        LogCheerFailed,
    };
}
