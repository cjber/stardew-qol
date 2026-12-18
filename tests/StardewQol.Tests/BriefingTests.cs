using System.Collections.Generic;
using System.Linq;
using StardewQol.Core;
using Xunit;

public class BriefingTests
{
    private static GameDate Fall24 => new(2, 2, 24);

    [Fact]
    public void RipeCropsAreReadyWhateverTheSeason()
    {
        Assert.Equal(CropOutlook.Ripe, BriefingRules.Outlook(new CropFacts(true, 0, false), Fall24));
    }

    [Fact]
    public void UnripeCropThatDiesAtSeasonEndWithersWhenItCannotFinishInTime()
    {
        // Fall 24 leaves 4 nights of growth: a crop 4 days off ripens on Fall 28, one 5 days off does not.
        Assert.Equal(CropOutlook.Growing, BriefingRules.Outlook(new CropFacts(false, 4, false), Fall24));
        Assert.Equal(CropOutlook.WithersUnripe, BriefingRules.Outlook(new CropFacts(false, 5, false), Fall24));
    }

    [Fact]
    public void CropThatGrowsNextSeasonNeverWithers()
    {
        Assert.Equal(CropOutlook.Growing, BriefingRules.Outlook(new CropFacts(false, 20, true), Fall24));
    }

    [Fact]
    public void LastDayOfSeasonHasNoNightsLeft()
    {
        Assert.Equal(0, BriefingRules.NightsLeftInSeason(new GameDate(1, 0, 28)));
        Assert.Equal(27, BriefingRules.NightsLeftInSeason(new GameDate(1, 0, 1)));
    }

    [Fact]
    public void DaysToRipeCountsFromTheCurrentPhase()
    {
        var phases = new[] { 1, 2, 3, 99999 };
        Assert.Equal(6, BriefingRules.DaysToRipe(phases, 0, 0));
        Assert.Equal(4, BriefingRules.DaysToRipe(phases, 1, 1));
        Assert.Equal(0, BriefingRules.DaysToRipe(phases, 3, 0));
    }

    [Fact]
    public void BirthdaysListTodayThroughTheLookAheadSoonestFirst()
    {
        var villagers = new[]
        {
            ("Sam", 2, 28),
            ("Abigail", 2, 24),
            ("Leah", 2, 25),
            ("Elliott", 2, 27),
            ("Penny", 3, 2),
            ("Vincent", 0, 10),
        };
        var found = BriefingRules.UpcomingBirthdays(villagers, Fall24);
        Assert.Equal(new[] { "Abigail", "Leah", "Elliott", "Sam", "Penny" }, found.Select(b => b.Name));
        Assert.Equal(new[] { 0, 1, 3, 4, 6 }, found.Select(b => b.DaysAway));
    }

    [Fact]
    public void BirthdaysWrapIntoTheNextSeasonAndYear()
    {
        var winter27 = new GameDate(1, 3, 27);
        var found = BriefingRules.UpcomingBirthdays(new[] { ("Alex", 0, 1), ("Pam", 3, 28) }, winter27);
        Assert.Equal(new[] { ("Pam", 1), ("Alex", 2) }, found.Select(b => (b.Name, b.DaysAway)));
    }

    [Fact]
    public void BirthdaysIgnoreInvalidDates()
    {
        Assert.Empty(BriefingRules.UpcomingBirthdays(new[] { ("Nobody", -1, 24), ("Nobody", 2, 0) }, Fall24));
    }

    [Fact]
    public void FestivalsComeFromTheGameDateKeys()
    {
        var dates = new Dictionary<string, string>
        {
            ["fall16"] = "Stardew Valley Fair",
            ["fall27"] = "Spirit's Eve",
            ["winter8"] = "Festival of Ice",
            ["broken"] = "Ignored",
        };
        var found = BriefingRules.UpcomingFestivals(dates, new GameDate(1, 2, 22));
        Assert.Equal(new[] { ("Spirit's Eve", 5) }, found.Select(f => (f.Name, f.DaysAway)));
        Assert.Equal(new[] { ("Spirit's Eve", 0) }, BriefingRules.UpcomingFestivals(dates, new GameDate(1, 2, 27)).Select(f => (f.Name, f.DaysAway)));
    }

    [Theory]
    [InlineData("spring13", 0, 13)]
    [InlineData("winter8", 3, 8)]
    [InlineData("Fall16", 2, 16)]
    public void FestivalKeysParse(string key, int season, int day)
    {
        Assert.True(BriefingRules.TryParseFestivalKey(key, out int s, out int d));
        Assert.Equal((season, day), (s, d));
    }

    [Theory]
    [InlineData("")]
    [InlineData("spring")]
    [InlineData("13")]
    [InlineData("spring0")]
    [InlineData("spring29")]
    [InlineData("monsoon3")]
    public void BadFestivalKeysAreRejected(string key) => Assert.False(BriefingRules.TryParseFestivalKey(key, out _, out _));

    [Fact]
    public void SpringFirstIsAMondayAndWeeksRepeat()
    {
        Assert.Equal(0, BriefingRules.DayOfWeek(new GameDate(1, 0, 1)));
        Assert.Equal(6, BriefingRules.DayOfWeek(new GameDate(1, 0, 7)));
        Assert.Equal(0, BriefingRules.DayOfWeek(new GameDate(1, 0, 8)));
        Assert.Equal(0, BriefingRules.DayOfWeek(new GameDate(2, 1, 1)));
    }

    [Theory]
    [InlineData("Rain", "briefing.weather.rain", true)]
    [InlineData("Storm", "briefing.weather.storm", true)]
    [InlineData("GreenRain", "briefing.weather.greenrain", true)]
    [InlineData("Snow", "briefing.weather.snow", false)]
    [InlineData("Wind", "briefing.weather.wind", false)]
    [InlineData("Sun", "briefing.weather.sun", false)]
    [InlineData("SomeModdedWeather", "briefing.weather.sun", false)]
    [InlineData(null, "briefing.weather.sun", false)]
    public void WeatherMapsToItsTextAndWatering(string? id, string key, bool waters)
    {
        Assert.Equal(key, BriefingRules.WeatherKey(id));
        Assert.Equal(waters, BriefingRules.WateredByWeather(id));
    }

    [Fact]
    public void DefaultFileDefinesEveryBriefingKey()
    {
        foreach (string key in BriefingText.TranslationKeys)
            Assert.True(TestStrings.DefaultValues.ContainsKey(key), $"{key} is missing from default.json");
        Assert.Equal(BriefingText.TranslationKeys.Count, BriefingText.TranslationKeys.Distinct().Count());
    }

    [Fact]
    public void CountdownKeysReadTodayTomorrowAndLater()
    {
        Assert.Equal("briefing.birthday.today", BriefingText.Countdown("birthday", 0));
        Assert.Equal("briefing.festival.tomorrow", BriefingText.Countdown("festival", 1));
        Assert.Equal("briefing.birthday.soon", BriefingText.Countdown("birthday", 5));
    }

    [Fact]
    public void BriefingDefaultsMatchTheReadme()
    {
        Assert.True(ConfigDefaults.BriefingEnabled);
        Assert.Equal("F5", ConfigDefaults.BriefingOpenKey);
        Assert.False(ConfigDefaults.BriefingOpenEachMorning);
    }
}
