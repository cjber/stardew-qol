using System;
using System.Collections.Generic;
using System.Linq;

namespace StardewQol.Core;

/// <summary>What a crop in the ground needs from the player today.</summary>
public enum CropOutlook
{
    /// <summary>Not ripe yet and on track to ripen before the season changes, or it survives into the next season.</summary>
    Growing,
    /// <summary>Ready to harvest now.</summary>
    Ripe,
    /// <summary>Will not ripen before the season ends and dies when it changes.</summary>
    WithersUnripe,
}

/// <summary>One crop as the briefing sees it.</summary>
public readonly record struct CropFacts(bool Ripe, int DaysToRipe, bool GrowsNextSeason);

/// <summary>A villager's birthday and how far away it is.</summary>
public readonly record struct BirthdayEntry(string Name, int DaysAway);

/// <summary>A festival and how far away it is.</summary>
public readonly record struct FestivalEntry(string Name, int DaysAway);

/// <summary>Game-independent rules behind the farm briefing: crop outlook, birthdays, festivals and weather.</summary>
public static class BriefingRules
{
    /// <summary>Days the briefing looks ahead for birthdays and festivals.</summary>
    public const int LookAheadDays = 7;

    /// <summary>Crops grow each night, so a crop planted today reaches the last day of the season after this many nights.</summary>
    public static int NightsLeftInSeason(GameDate today) => GameDate.DaysPerSeason - today.Day;

    /// <summary>Whether the crop is ready, healthy, or will die unripe when the season changes.</summary>
    public static CropOutlook Outlook(CropFacts crop, GameDate today)
    {
        if (crop.Ripe)
            return CropOutlook.Ripe;
        if (crop.GrowsNextSeason)
            return CropOutlook.Growing;
        return crop.DaysToRipe > NightsLeftInSeason(today) ? CropOutlook.WithersUnripe : CropOutlook.Growing;
    }

    /// <summary>Days of growth left, from the days each phase takes. The final phase has no end, so it adds nothing.</summary>
    public static int DaysToRipe(IReadOnlyList<int> phaseDays, int currentPhase, int dayOfCurrentPhase)
    {
        if (currentPhase >= phaseDays.Count - 1)
            return 0;
        int days = -dayOfCurrentPhase;
        for (int phase = currentPhase; phase < phaseDays.Count - 1; phase++)
            days += phaseDays[phase];
        return Math.Max(0, days);
    }

    /// <summary>Birthdays from today through <paramref name="withinDays"/> days ahead, soonest first, then by name.</summary>
    public static IReadOnlyList<BirthdayEntry> UpcomingBirthdays(
        IEnumerable<(string Name, int SeasonIndex, int Day)> villagers, GameDate today, int withinDays = LookAheadDays)
    {
        var found = new List<BirthdayEntry>();
        foreach (var (name, seasonIndex, day) in villagers)
        {
            if (seasonIndex is < 0 or > 3 || day is < 1 or > GameDate.DaysPerSeason)
                continue;
            int away = DaysUntilYearly(today, seasonIndex, day);
            if (away <= withinDays)
                found.Add(new BirthdayEntry(name, away));
        }
        return found.OrderBy(b => b.DaysAway).ThenBy(b => b.Name, StringComparer.Ordinal).ToList();
    }

    /// <summary>Festivals from today through <paramref name="withinDays"/> days ahead, from the game's festival dates keyed like <c>fall16</c>.</summary>
    public static IReadOnlyList<FestivalEntry> UpcomingFestivals(
        IReadOnlyDictionary<string, string> festivalDates, GameDate today, int withinDays = LookAheadDays)
    {
        var found = new List<FestivalEntry>();
        foreach (var (key, name) in festivalDates)
        {
            if (!TryParseFestivalKey(key, out int seasonIndex, out int day))
                continue;
            int away = DaysUntilYearly(today, seasonIndex, day);
            if (away <= withinDays)
                found.Add(new FestivalEntry(name, away));
        }
        return found.OrderBy(f => f.DaysAway).ThenBy(f => f.Name, StringComparer.Ordinal).ToList();
    }

    /// <summary>Parses a festival key such as <c>spring13</c> or <c>winter8</c>.</summary>
    public static bool TryParseFestivalKey(string key, out int seasonIndex, out int day)
    {
        seasonIndex = -1;
        day = 0;
        int split = 0;
        while (split < key.Length && !char.IsDigit(key[split]))
            split++;
        if (split == 0 || split == key.Length || !int.TryParse(key.AsSpan(split), out day))
            return false;
        seasonIndex = GameDate.ParseSeason(key[..split]);
        return seasonIndex >= 0 && day is >= 1 and <= GameDate.DaysPerSeason;
    }

    /// <summary>Days from today to the next time the season and day come round, counting today as 0.</summary>
    public static int DaysUntilYearly(GameDate today, int seasonIndex, int day)
    {
        int target = seasonIndex * GameDate.DaysPerSeason + day - 1;
        int current = today.SeasonIndex * GameDate.DaysPerSeason + today.Day - 1;
        return (target - current + GameDate.DaysPerYear) % GameDate.DaysPerYear;
    }

    /// <summary>Day of the week for a date, 0 for Monday: spring 1 is a Monday.</summary>
    public static int DayOfWeek(GameDate today) => today.AbsoluteDay % 7;

    /// <summary>Translation key for a weather id such as <c>Sun</c> or <c>GreenRain</c>; unknown ids read as sunny.</summary>
    public static string WeatherKey(string? weatherId) => weatherId switch
    {
        "Rain" => "briefing.weather.rain",
        "Storm" => "briefing.weather.storm",
        "Wind" => "briefing.weather.wind",
        "Snow" => "briefing.weather.snow",
        "GreenRain" => "briefing.weather.greenrain",
        "Festival" => "briefing.weather.festival",
        "Wedding" => "briefing.weather.wedding",
        _ => "briefing.weather.sun",
    };

    /// <summary>Whether the weather waters crops by itself.</summary>
    public static bool WateredByWeather(string? weatherId) => weatherId is "Rain" or "Storm" or "GreenRain";
}
