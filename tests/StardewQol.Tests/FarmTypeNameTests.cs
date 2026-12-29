using StardewQol.Core;
using Xunit;

public class FarmTypeNameTests
{
    [Theory]
    [InlineData(0, "Character_FarmStandard")]
    [InlineData(1, "Character_FarmFishing")]
    [InlineData(2, "Character_FarmForaging")]
    [InlineData(3, "Character_FarmMining")]
    [InlineData(4, "Character_FarmCombat")]
    [InlineData(5, "Character_FarmFourCorners")]
    [InlineData(6, "Character_FarmBeach")]
    [InlineData(7, null)]
    public void BuiltInTypesUseTheCharacterCreationTooltipAndAdditionalFarmsSupplyTheirOwn(int farm, string? expected) =>
        Assert.Equal(expected, FarmTypeName.BuiltInTooltipKey(farm));

    [Theory]
    [InlineData("Meadow Farm_A gentle start", "Meadow Farm")]
    [InlineData("Meadow Farm_With_Underscores_in_the_description", "Meadow Farm")]
    [InlineData("Meadow Farm", "Meadow Farm")]
    public void TooltipNameIsTheTextBeforeTheFirstUnderscore(string tooltip, string expected) =>
        Assert.Equal(expected, FarmTypeName.FromTooltip(tooltip, "Fallback"));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("_only a description")]
    [InlineData("   _only a description")]
    public void MissingOrEmptyTooltipNameFallsBack(string? tooltip) =>
        Assert.Equal("Fallback", FarmTypeName.FromTooltip(tooltip, "Fallback"));

    [Fact]
    public void TooltipPathSplitsAssetNameAndKey()
    {
        Assert.True(FarmTypeName.TryParseTooltipPath("Mods/Example/FarmTypes:MyFarm", out var asset, out var key));
        Assert.Equal("Mods/Example/FarmTypes", asset);
        Assert.Equal("MyFarm", key);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("NoSeparator")]
    [InlineData(":MyFarm")]
    [InlineData("Mods/Example/FarmTypes:")]
    [InlineData(" :MyFarm")]
    public void MalformedTooltipPathIsRejected(string? path)
    {
        Assert.False(FarmTypeName.TryParseTooltipPath(path, out _, out _));
    }
}
