using StardewQol.Core;
using Xunit;

public class MenuLayoutTests
{
    [Fact]
    public void EnglishLabelsKeepTheOriginalPositions()
    {
        Assert.Equal(200, MenuLayout.RepeatArrowX(60, 122, 200));
        Assert.Equal(330, MenuLayout.RepeatSpan(252));
        Assert.Equal(870, MenuLayout.AddLabelX(940, 65));
        Assert.Equal(180, MenuLayout.RescanWidth(85));
    }

    // Dialogue and small font widths measured from the German, Russian and French game assets.
    [Theory]
    [InlineData(148, 168, 120, 172)]
    [InlineData(86, 186, 114, 198)]
    [InlineData(168, 307, 129, 105)]
    public void TranslatedLabelsClearTheArrowsAndButtons(int repeat, int option, int add, int rescan)
    {
        int arrow = MenuLayout.RepeatArrowX(60, repeat, 200);
        int span = MenuLayout.RepeatSpan(option);
        int addX = MenuLayout.AddLabelX(940, add);
        Assert.True(arrow >= 60 + repeat + 16);
        Assert.True(span - MenuLayout.ArrowWidth >= option + 24);
        Assert.True(arrow + span + MenuLayout.ArrowWidth < addX);
        Assert.True(addX + add < 940);
        Assert.True(MenuLayout.RescanWidth(rescan) >= rescan + 40);
    }
}
