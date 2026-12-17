using System.Collections.Generic;
using System.Linq;
using StardewQol.Core;
using Xunit;

public class WorldInfoTests
{
    private static readonly IWorldStrings Strings = TestStrings.Default;

    private static WorldFacts Facts(RecordedOptions? recorded = null, bool? bundlesMatch = true, float margin = 1f) =>
        new("Willow", "Standard", 123456789UL, LegacyRandom: false, RemixedMineChests: true, MonstersAtNight: false,
            margin, bundlesMatch, CabinsOnFarm: 2, recorded);

    private static string Value(WorldFacts facts, string label) =>
        WorldInfo.Lines(facts, Strings).Single(l => l.Label == label).Value;

    [Fact]
    public void RecordedOptionsRoundTripThroughModData()
    {
        var options = new RecordedOptions(18446744073709551615UL, true, true, 3, true);
        var data = new Dictionary<string, string>(options.ToModData());
        Assert.Equal(options, RecordedOptions.FromModData(data, options.Seed));
    }

    [Fact]
    public void RecordedOptionsFromTheReplacedModAreRead()
    {
        var legacy = new Dictionary<string, string>
        {
            [RecordedOptions.LegacyPrefix + "Seed"] = "42",
            [RecordedOptions.LegacyPrefix + "RemixedBundles"] = "true",
            [RecordedOptions.LegacyPrefix + "YearOneCompletable"] = "false",
            [RecordedOptions.LegacyPrefix + "StartingCabins"] = "2",
            [RecordedOptions.LegacyPrefix + "CabinsSeparate"] = "true",
        };
        Assert.Equal(new RecordedOptions(42, true, false, 2, true), RecordedOptions.FromModData(legacy, 42));
    }

    [Fact]
    public void RecordedOptionsFromAnotherSeedAreIgnored()
    {
        var data = new Dictionary<string, string>(new RecordedOptions(1, false, false, 0, false).ToModData());
        Assert.Null(RecordedOptions.FromModData(data, 2));
    }

    [Fact]
    public void MissingOrMalformedModDataReadsAsNotRecorded()
    {
        Assert.Null(RecordedOptions.FromModData(new Dictionary<string, string>(), 1));
        var data = new Dictionary<string, string>(new RecordedOptions(1, false, false, 0, false).ToModData());
        data[RecordedOptions.Prefix + "StartingCabins"] = "-1";
        Assert.Null(RecordedOptions.FromModData(data, 1));
        data[RecordedOptions.Prefix + "StartingCabins"] = "1";
        data[RecordedOptions.Prefix + "RemixedBundles"] = "maybe";
        Assert.Null(RecordedOptions.FromModData(data, 1));
    }

    [Fact]
    public void ShowsSeedFarmAndPersistedOptions()
    {
        var facts = Facts();
        Assert.Equal("123456789", Value(facts, "World seed"));
        Assert.Equal("Willow (Standard)", Value(facts, "Farm"));
        Assert.Equal("Remixed", Value(facts, "Mine rewards"));
        Assert.Equal("Off", Value(facts, "Spawn monsters on the farm"));
        Assert.Equal("Off", Value(facts, "Legacy randomization"));
    }

    [Fact]
    public void RecordedOptionsWinOverDetection()
    {
        var facts = Facts(new RecordedOptions(123456789UL, true, true, 1, false), bundlesMatch: true);
        Assert.Equal("Remixed", Value(facts, "Community Center bundles"));
        Assert.Equal("On", Value(facts, "Guarantee year 1 completable"));
        Assert.Equal("1", Value(facts, "Starting cabins"));
        Assert.Equal("Nearby", Value(facts, "Cabin layout"));
    }

    [Fact]
    public void WithoutRecordFallsBackToDetectionOrNotRecorded()
    {
        Assert.Equal("Normal", Value(Facts(bundlesMatch: true), "Community Center bundles"));
        Assert.Equal("Remixed (detected)", Value(Facts(bundlesMatch: false), "Community Center bundles"));
        Assert.Equal("Not recorded", Value(Facts(bundlesMatch: null), "Community Center bundles"));
        Assert.Equal("Not recorded", Value(Facts(), "Guarantee year 1 completable"));
        Assert.Equal("Not recorded (2 on the farm now)", Value(Facts(), "Starting cabins"));
        Assert.Equal("Not recorded", Value(Facts(), "Cabin layout"));
    }

    [Theory]
    [InlineData(1f, "Normal")]
    [InlineData(0.75f, "75%")]
    [InlineData(0.5f, "50%")]
    [InlineData(0.25f, "25%")]
    public void FormatsProfitMargin(float modifier, string expected) =>
        Assert.Equal(expected, WorldInfo.ProfitMargin(modifier, Strings));

    [Fact]
    public void LetterTextUsesLineBreaksAndExplainsMissingRecord()
    {
        var text = WorldInfo.LetterText(Facts(), Strings);
        Assert.StartsWith("World Almanac^Farm: Willow (Standard)^World seed: 123456789", text);
        Assert.Contains("Start a new farm with this mod installed", text);
        Assert.DoesNotContain("Start a new farm", WorldInfo.LetterText(
            Facts(new RecordedOptions(123456789UL, false, false, 0, false)), Strings));
    }

    [Fact]
    public void CopyMessageConfirmsTheSeedOrReportsFailure()
    {
        Assert.Equal("World seed copied to clipboard: 424242", WorldInfo.CopyMessage(true, 424242UL, Strings));
        Assert.Equal("Could not copy the world seed to the clipboard.", WorldInfo.CopyMessage(false, 424242UL, Strings));
    }
}
