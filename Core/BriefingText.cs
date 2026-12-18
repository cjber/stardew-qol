using System.Collections.Generic;

namespace StardewQol.Core;

/// <summary>Translation keys used by the farm briefing page and settings.</summary>
public static class BriefingText
{
    public const string FeatureName = "feature.briefing";
    public const string GmcmSection = "gmcm.section.briefing";
    public const string ConfigOpenKeyName = "briefing.config.open-key.name";
    public const string ConfigOpenKeyTooltip = "briefing.config.open-key.tooltip";
    public const string ConfigMorningName = "briefing.config.morning.name";
    public const string ConfigMorningTooltip = "briefing.config.morning.tooltip";

    public const string Title = "briefing.title";
    public const string Date = "briefing.date";
    public const string SectionWeather = "briefing.section.weather";
    public const string SectionTown = "briefing.section.town";
    public const string SectionFarm = "briefing.section.farm";
    public const string SectionReminders = "briefing.section.reminders";
    public const string WeatherToday = "briefing.weather.today";
    public const string WeatherTomorrow = "briefing.weather.tomorrow";
    public const string TownNothing = "briefing.town.nothing";
    public const string FarmNothing = "briefing.farm.nothing";
    public const string FarmRipe = "briefing.farm.ripe";
    public const string FarmWithering = "briefing.farm.withering";
    public const string FarmWater = "briefing.farm.water";
    public const string FarmRain = "briefing.farm.rain";
    public const string FarmMachines = "briefing.farm.machines";
    public const string RemindersNothing = "briefing.reminders.nothing";
    public const string ReminderToday = "briefing.reminders.today";
    public const string ReminderLater = "briefing.reminders.later";

    public static string DayName(int dayOfWeek) => $"briefing.day.{dayOfWeek}";

    /// <summary>Translation key for a birthday or festival line, which reads differently today, tomorrow and later.</summary>
    public static string Countdown(string kind, int daysAway) =>
        $"briefing.{kind}.{(daysAway == 0 ? "today" : daysAway == 1 ? "tomorrow" : "soon")}";

    public static IReadOnlyList<string> TranslationKeys { get; } = BuildKeys();

    private static IReadOnlyList<string> BuildKeys()
    {
        var keys = new List<string>
        {
            FeatureName, GmcmSection, ConfigOpenKeyName, ConfigOpenKeyTooltip, ConfigMorningName, ConfigMorningTooltip,
            Title, Date, SectionWeather, SectionTown, SectionFarm, SectionReminders, WeatherToday, WeatherTomorrow,
            TownNothing, FarmNothing, FarmRipe, FarmWithering, FarmWater, FarmRain, FarmMachines,
            RemindersNothing, ReminderToday, ReminderLater, "date.short",
        };
        for (int day = 0; day < 7; day++)
            keys.Add(DayName(day));
        foreach (string id in new[] { "Sun", "Rain", "Storm", "Wind", "Snow", "GreenRain", "Festival", "Wedding" })
            keys.Add(BriefingRules.WeatherKey(id));
        foreach (string kind in new[] { "birthday", "festival" })
        {
            for (int away = 0; away <= 2; away++)
                keys.Add(Countdown(kind, away));
        }
        return keys;
    }
}
