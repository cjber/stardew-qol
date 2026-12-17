using StardewQol.Core;
using Xunit;

public class WorldConfigRulesTests
{
    [Theory]
    [InlineData(true, true, true)]
    [InlineData(true, false, false)]
    [InlineData(false, true, false)]
    [InlineData(false, false, false)]
    public void SeedMessageShowsOnlyWhenEnabledWithAPlayer(bool enabled, bool playerLoaded, bool expected) =>
        Assert.Equal(expected, ConfigRules.ShouldShowSeedOnLoad(enabled, playerLoaded));

    [Theory]
    [InlineData(true, false, true)]
    [InlineData(true, true, false)]
    [InlineData(false, false, false)]
    [InlineData(false, true, false)]
    public void RecipeIsTaughtOnlyWhenEnabledAndNotAlreadyKnown(bool enabled, bool alreadyKnown, bool expected) =>
        Assert.Equal(expected, ConfigRules.ShouldTeachRecipe(enabled, alreadyKnown));

    [Theory]
    [InlineData(null, "F7", "F7")]
    [InlineData("", "F7", "F7")]
    [InlineData("   ", "F7", "F7")]
    [InlineData("F6", "F7", "F6")]
    [InlineData("  F9  ", "F8", "F9")]
    public void BlankKeybindFallsBackToTheFeatureDefault(string? configured, string fallback, string expected) =>
        Assert.Equal(expected, ConfigRules.MenuKeyOrDefault(configured, fallback));
}
