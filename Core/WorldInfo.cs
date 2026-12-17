using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace StardewQol.Core;

/// <summary>New-game choices the game forgets after creation, recorded into the save by this mod.</summary>
public sealed record RecordedOptions(
    ulong Seed,
    bool RemixedBundles,
    bool YearOneCompletable,
    int StartingCabins,
    bool CabinsSeparate)
{
    public const string Prefix = StorageKeys.RecordedPrefix;
    public const string LegacyPrefix = StorageKeys.LegacyRecordedPrefix;

    public IReadOnlyDictionary<string, string> ToModData() => new Dictionary<string, string>
    {
        [Prefix + "Seed"] = Seed.ToString(CultureInfo.InvariantCulture),
        [Prefix + "RemixedBundles"] = Bool(RemixedBundles),
        [Prefix + "YearOneCompletable"] = Bool(YearOneCompletable),
        [Prefix + "StartingCabins"] = StartingCabins.ToString(CultureInfo.InvariantCulture),
        [Prefix + "CabinsSeparate"] = Bool(CabinsSeparate),
    };

    /// <summary>Read recorded options back, or null when they are missing, malformed or belong to another world seed.</summary>
    public static RecordedOptions? FromModData(IReadOnlyDictionary<string, string> data, ulong currentSeed) =>
        Read(data, Prefix, currentSeed) ?? Read(data, LegacyPrefix, currentSeed);

    private static RecordedOptions? Read(IReadOnlyDictionary<string, string> data, string prefix, ulong currentSeed)
    {
        if (!TryGet(data, prefix, "Seed", out var seedText)
            || !ulong.TryParse(seedText, NumberStyles.None, CultureInfo.InvariantCulture, out var seed)
            || seed != currentSeed
            || !TryBool(data, prefix, "RemixedBundles", out var remixed)
            || !TryBool(data, prefix, "YearOneCompletable", out var yearOne)
            || !TryGet(data, prefix, "StartingCabins", out var cabinsText)
            || !int.TryParse(cabinsText, NumberStyles.None, CultureInfo.InvariantCulture, out var cabins)
            || !TryBool(data, prefix, "CabinsSeparate", out var separate))
            return null;
        return new RecordedOptions(seed, remixed, yearOne, cabins, separate);
    }

    private static string Bool(bool value) => value ? "true" : "false";

    private static bool TryGet(IReadOnlyDictionary<string, string> data, string prefix, string key, out string value)
    {
        if (data.TryGetValue(prefix + key, out var found))
        {
            value = found;
            return true;
        }
        value = "";
        return false;
    }

    private static bool TryBool(IReadOnlyDictionary<string, string> data, string prefix, string key, out bool value)
    {
        value = false;
        return TryGet(data, prefix, key, out var text) && bool.TryParse(text, out value);
    }
}

/// <summary>What the game still knows about the loaded world.</summary>
public sealed record WorldFacts(
    string FarmName,
    string FarmType,
    ulong Seed,
    bool LegacyRandom,
    bool RemixedMineChests,
    bool MonstersAtNight,
    float ProfitMargin,
    bool? BundlesMatchDefault,
    int CabinsOnFarm,
    RecordedOptions? Recorded);

public sealed record InfoLine(string Label, string Value);

public static class WorldInfo
{
    public static IReadOnlyList<InfoLine> Lines(WorldFacts facts, IWorldStrings strings)
    {
        var recorded = facts.Recorded;
        return new List<InfoLine>
        {
            new(strings.Get(TranslationKeys.LineFarm), $"{facts.FarmName} ({facts.FarmType})"),
            new(strings.Get(TranslationKeys.LineSeed), facts.Seed.ToString(CultureInfo.InvariantCulture)),
            new(strings.Get(TranslationKeys.LineBundles), Bundles(facts, strings)),
            new(strings.Get(TranslationKeys.LineYearOne), recorded is null
                ? strings.Get(TranslationKeys.ValueNotRecorded)
                : OnOff(recorded.YearOneCompletable, strings)),
            new(strings.Get(TranslationKeys.LineMineRewards), facts.RemixedMineChests
                ? strings.Get(TranslationKeys.ValueRemixed)
                : strings.Get(TranslationKeys.ValueNormal)),
            new(strings.Get(TranslationKeys.LineMonsters), OnOff(facts.MonstersAtNight, strings)),
            new(strings.Get(TranslationKeys.LineProfit), ProfitMargin(facts.ProfitMargin, strings)),
            new(strings.Get(TranslationKeys.LineCabins), recorded is null
                ? strings.Format(TranslationKeys.ValueCabinsNotRecorded, facts.CabinsOnFarm)
                : recorded.StartingCabins.ToString(CultureInfo.InvariantCulture)),
            new(strings.Get(TranslationKeys.LineCabinLayout), recorded is null
                ? strings.Get(TranslationKeys.ValueNotRecorded)
                : recorded.CabinsSeparate
                    ? strings.Get(TranslationKeys.ValueCabinSeparate)
                    : strings.Get(TranslationKeys.ValueCabinNearby)),
            new(strings.Get(TranslationKeys.LineLegacy), OnOff(facts.LegacyRandom, strings)),
        };
    }

    /// <summary>Text for the in-game letter viewer, where ^ breaks a line.</summary>
    public static string LetterText(WorldFacts facts, IWorldStrings strings)
    {
        var parts = new List<string> { strings.Get(TranslationKeys.ItemName) };
        foreach (var line in Lines(facts, strings))
            parts.Add($"{line.Label}: {line.Value}");
        if (facts.Recorded is null)
            parts.Add(strings.Get(TranslationKeys.PageMissingRecordNote));
        return string.Join("^", parts);
    }

    public static string SeedMessage(ulong seed, IWorldStrings strings) =>
        strings.Format(TranslationKeys.MessageSeed, seed);

    public static string CopyMessage(bool copied, ulong seed, IWorldStrings strings) =>
        copied
            ? strings.Format(TranslationKeys.MessageCopied, seed)
            : strings.Get(TranslationKeys.MessageCopyFailed);

    public static string Bundles(WorldFacts facts, IWorldStrings strings)
    {
        if (facts.Recorded is not null)
            return facts.Recorded.RemixedBundles
                ? strings.Get(TranslationKeys.ValueRemixed)
                : strings.Get(TranslationKeys.ValueNormal);
        return facts.BundlesMatchDefault switch
        {
            true => strings.Get(TranslationKeys.ValueNormal),
            false => strings.Get(TranslationKeys.ValueRemixedDetected),
            null => strings.Get(TranslationKeys.ValueNotRecorded),
        };
    }

    /// <summary>Compare the save's bundles with the normal defaults, or null when the save has no bundle data.</summary>
    public static bool? BundlesMatchDefault(
        IReadOnlyDictionary<string, string>? current,
        IReadOnlyDictionary<string, string> defaults)
    {
        if (current is null || current.Count == 0)
            return null;
        return defaults.Count == current.Count
            && defaults.All(p => current.TryGetValue(p.Key, out var value) && value == p.Value);
    }

    public static string ProfitMargin(float modifier, IWorldStrings strings)
    {
        if (Math.Abs(modifier - 1f) < 0.001f)
            return strings.Get(TranslationKeys.ValueNormal);
        var percent = (int)Math.Round(modifier * 100);
        return strings.Format(TranslationKeys.ValueProfitPercent, percent);
    }

    private static string OnOff(bool value, IWorldStrings strings) =>
        strings.Get(value ? TranslationKeys.ValueOn : TranslationKeys.ValueOff);
}
