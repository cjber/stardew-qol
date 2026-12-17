using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using StardewQol.Core;
using Xunit;

public class WorldDocumentedRulesTests
{
    private static readonly IWorldStrings Strings = TestStrings.Default;

    private static WorldFacts Facts(RecordedOptions? recorded = null) =>
        new("Willow", "Standard", 123456789UL, LegacyRandom: false, RemixedMineChests: true, MonstersAtNight: false,
            1f, true, CabinsOnFarm: 2, recorded);

    private static string Value(WorldFacts facts, string label) =>
        WorldInfo.Lines(facts, Strings).Single(l => l.Label == label).Value;

    [Fact]
    public void PageListsEveryDocumentedDetailInOrder()
    {
        var expected = new[]
        {
            "Farm",
            "World seed",
            "Community Center bundles",
            "Guarantee year 1 completable",
            "Mine rewards",
            "Spawn monsters on the farm",
            "Profit margin",
            "Starting cabins",
            "Cabin layout",
            "Legacy randomization",
        };
        var lines = WorldInfo.Lines(Facts(), Strings);
        Assert.Equal(expected, lines.Select(l => l.Label));
        Assert.All(lines, l => Assert.False(string.IsNullOrWhiteSpace(l.Value)));
    }

    [Fact]
    public void SeedMessageShowsTheWorldSeed()
    {
        Assert.Equal("World seed: 424242", WorldInfo.SeedMessage(424242UL, Strings));
    }

    [Fact]
    public void BundleDetectionComparesTheSaveWithTheDefaultBundles()
    {
        var defaults = new Dictionary<string, string>
        {
            ["Pantry"] = "a/b/c",
            ["Fish Tank"] = "d/e/f",
        };
        Assert.True(WorldInfo.BundlesMatchDefault(new Dictionary<string, string>(defaults), defaults));
        Assert.False(WorldInfo.BundlesMatchDefault(
            new Dictionary<string, string> { ["Pantry"] = "x/y/z", ["Fish Tank"] = "d/e/f" },
            defaults));
        Assert.False(WorldInfo.BundlesMatchDefault(
            new Dictionary<string, string> { ["Pantry"] = "a/b/c" },
            defaults));
        Assert.Null(WorldInfo.BundlesMatchDefault(new Dictionary<string, string>(), defaults));
        Assert.Null(WorldInfo.BundlesMatchDefault(null, defaults));
    }

    [Fact]
    public void AlmanacRecipeUsesFiveWoodAndFiveFiber()
    {
        var fields = AlmanacData.RecipeData.Split('/');
        Assert.Equal(6, fields.Length);

        var parts = fields[0].Split(' ');
        Assert.Equal(0, parts.Length % 2);
        var ingredients = new Dictionary<string, int>();
        for (var i = 0; i < parts.Length; i += 2)
            ingredients[parts[i]] = int.Parse(parts[i + 1], CultureInfo.InvariantCulture);

        Assert.Equal(2, ingredients.Count);
        Assert.Equal(5, ingredients["388"]);
        Assert.Equal(5, ingredients["771"]);
        Assert.Equal(AlmanacData.ItemId, fields[2]);
        Assert.Equal("false", fields[3]);
        Assert.Equal("null", fields[4]);
    }

    [Fact]
    public void AlmanacItemHasPlayerFacingNameAndDescription()
    {
        Assert.Equal("World Almanac", Strings.Get(TranslationKeys.ItemName));
        Assert.Equal("(O)" + AlmanacData.ItemId, AlmanacData.QualifiedItemId);
        Assert.False(string.IsNullOrWhiteSpace(Strings.Get(TranslationKeys.ItemDescription)));
    }

    [Fact]
    public void ConfigDefaultsMatchTheDocumentedValues()
    {
        Assert.Equal("F6", ConfigDefaults.AlmanacOpenKey);
        Assert.Equal("F9", ConfigDefaults.AlmanacCopyKey);
        Assert.True(ConfigDefaults.WorldAlmanacEnabled);
        Assert.True(ConfigDefaults.ShowSeedOnLoad);
        Assert.True(ConfigDefaults.TeachAlmanacRecipe);
    }

    [Fact]
    public void RecordedNormalBundlesAndSeparateCabinsAreShown()
    {
        var facts = Facts(new RecordedOptions(123456789UL, false, false, 0, true));
        Assert.Equal("Normal", Value(facts, "Community Center bundles"));
        Assert.Equal("Off", Value(facts, "Guarantee year 1 completable"));
        Assert.Equal("0", Value(facts, "Starting cabins"));
        Assert.Equal("Separate", Value(facts, "Cabin layout"));
    }

    [Fact]
    public void RecordedOptionsUseTheModPrefixForEveryKey()
    {
        var data = new RecordedOptions(7, true, false, 2, true).ToModData();
        Assert.Equal(5, data.Count);
        Assert.All(data.Keys, key => Assert.StartsWith(RecordedOptions.Prefix, key));
    }

    [Fact]
    public void LetterTextIncludesEveryLineAndTheMissingRecordNote()
    {
        var facts = Facts();
        var text = WorldInfo.LetterText(facts, Strings);
        foreach (var line in WorldInfo.Lines(facts, Strings))
            Assert.Contains($"{line.Label}: {line.Value}", text);
        Assert.Contains("Start a new farm with this mod installed", text);
    }
}
