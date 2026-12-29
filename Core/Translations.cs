using System;
using System.Globalization;

namespace StardewQol.Core;

/// <summary>Resolves translation keys for the current game language.</summary>
public interface IWorldStrings
{
    string Get(string key);
}

public static class WorldStringsExtensions
{
    /// <summary>Get a translated template and fill its numbered placeholders using invariant formatting.</summary>
    public static string Format(this IWorldStrings strings, string key, params object[] args) =>
        string.Format(CultureInfo.InvariantCulture, strings.Get(key), args);
}

/// <summary>Every translation key the mod uses.</summary>
public static class TranslationKeys
{
    public const string ItemName = "item.name";
    public const string ItemDescription = "item.description";

    public const string LineFarm = "line.farm";
    public const string LineSeed = "line.seed";
    public const string LineBundles = "line.bundles";
    public const string LineYearOne = "line.year-one";
    public const string LineMineRewards = "line.mine-rewards";
    public const string LineMonsters = "line.monsters";
    public const string LineProfit = "line.profit";
    public const string LineCabins = "line.cabins";
    public const string LineCabinLayout = "line.cabin-layout";
    public const string LineLegacy = "line.legacy";

    public const string ValueOn = "value.on";
    public const string ValueOff = "value.off";
    public const string ValueNormal = "value.normal";
    public const string ValueRemixed = "value.remixed";
    public const string ValueRemixedDetected = "value.remixed-detected";
    public const string ValueNotRecorded = "value.not-recorded";
    public const string ValueCabinsNotRecorded = "value.cabins-not-recorded";
    public const string ValueCabinSeparate = "value.cabin-separate";
    public const string ValueCabinNearby = "value.cabin-nearby";
    public const string ValueProfitPercent = "value.profit-percent";

    public const string PageMissingRecordNote = "page.missing-record-note";

    public const string MessageSeed = "message.seed";
    public const string MessageCopied = "message.copied";
    public const string MessageCopyFailed = "message.copy-failed";

    public const string CommandDescription = "command.description";
    public const string CommandLoadFirst = "command.load-first";
    public const string CommandNoPlayer = "command.no-player";

    public const string LogCopyFailed = "log.copy-failed";
    public const string LogRecorded = "log.recorded";

    public const string ConfigOpenKeyName = "config.open-key.name";
    public const string ConfigOpenKeyTooltip = "config.open-key.tooltip";
    public const string ConfigCopyKeyName = "config.copy-key.name";
    public const string ConfigCopyKeyTooltip = "config.copy-key.tooltip";
    public const string ConfigShowSeedName = "config.show-seed.name";
    public const string ConfigShowSeedTooltip = "config.show-seed.tooltip";
    public const string ConfigTeachRecipeName = "config.teach-recipe.name";
    public const string ConfigTeachRecipeTooltip = "config.teach-recipe.tooltip";

    public static readonly string[] All =
    {
        ItemName,
        ItemDescription,
        LineFarm,
        LineSeed,
        LineBundles,
        LineYearOne,
        LineMineRewards,
        LineMonsters,
        LineProfit,
        LineCabins,
        LineCabinLayout,
        LineLegacy,
        ValueOn,
        ValueOff,
        ValueNormal,
        ValueRemixed,
        ValueRemixedDetected,
        ValueNotRecorded,
        ValueCabinsNotRecorded,
        ValueCabinSeparate,
        ValueCabinNearby,
        ValueProfitPercent,
        PageMissingRecordNote,
        MessageSeed,
        MessageCopied,
        MessageCopyFailed,
        CommandDescription,
        CommandLoadFirst,
        CommandNoPlayer,
        LogCopyFailed,
        LogRecorded,
        ConfigOpenKeyName,
        ConfigOpenKeyTooltip,
        ConfigCopyKeyName,
        ConfigCopyKeyTooltip,
        ConfigShowSeedName,
        ConfigShowSeedTooltip,
        ConfigTeachRecipeName,
        ConfigTeachRecipeTooltip,
    };
}
