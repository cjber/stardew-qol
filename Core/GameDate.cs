using System;

namespace StardewQol.Core;

/// <summary>An in-game date: a 28-day season, four seasons a year, starting at year 1.</summary>
public readonly record struct GameDate(int Year, int SeasonIndex, int Day) : IComparable<GameDate>
{
    public const int DaysPerSeason = 28;
    public const int DaysPerYear = DaysPerSeason * 4;

    /// <summary>Latest year a reminder can be set for, which keeps day arithmetic far from integer overflow.</summary>
    public const int MaxYear = 9999;

    public static readonly string[] Seasons = { "spring", "summer", "fall", "winter" };

    /// <summary>Days since spring 1 of year 1 (which is 0).</summary>
    public int AbsoluteDay => (Year - 1) * DaysPerYear + SeasonIndex * DaysPerSeason + (Day - 1);

    public bool IsValid => Year is >= 1 and <= MaxYear && SeasonIndex is >= 0 and <= 3 && Day is >= 1 and <= DaysPerSeason;

    public static GameDate FromAbsoluteDay(int absoluteDay)
    {
        if (absoluteDay < 0)
            throw new ArgumentOutOfRangeException(nameof(absoluteDay));
        return new GameDate(
            absoluteDay / DaysPerYear + 1,
            absoluteDay % DaysPerYear / DaysPerSeason,
            absoluteDay % DaysPerSeason + 1);
    }

    /// <summary>Season index for a name such as "spring" or "Fall", or -1 when unknown.</summary>
    public static int ParseSeason(string name)
    {
        string key = name.Trim().ToLowerInvariant();
        if (key == "autumn")
            key = "fall";
        return Array.IndexOf(Seasons, key);
    }

    /// <summary>Translation key for the season's display name.</summary>
    public static string SeasonKey(int seasonIndex) => $"season.{Seasons[seasonIndex]}";

    public GameDate AddDays(int days) => FromAbsoluteDay(AbsoluteDay + days);

    public int CompareTo(GameDate other) => AbsoluteDay.CompareTo(other.AbsoluteDay);

    public static bool operator <(GameDate a, GameDate b) => a.AbsoluteDay < b.AbsoluteDay;
    public static bool operator >(GameDate a, GameDate b) => a.AbsoluteDay > b.AbsoluteDay;
    public static bool operator <=(GameDate a, GameDate b) => a.AbsoluteDay <= b.AbsoluteDay;
    public static bool operator >=(GameDate a, GameDate b) => a.AbsoluteDay >= b.AbsoluteDay;

    public override string ToString()
    {
        string season = Seasons[SeasonIndex];
        return $"{char.ToUpperInvariant(season[0])}{season[1..]} {Day}, Year {Year}";
    }
}
