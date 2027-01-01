using System;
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

        int rowButtonWidth = MenuLayout.ScannerRowButtonWidth(85, 70, 65);
        Assert.Equal(180, rowButtonWidth);
        Assert.Equal(80 + 1064 - 212, MenuLayout.ScannerRowButtonX(80, 1064, rowButtonWidth));
        Assert.Equal(1064 - 240, MenuLayout.ScannerRowTextWidth(1064, rowButtonWidth));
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

    [Theory]
    [InlineData(106f, 122f, 172f, 212)]
    [InlineData(165.2f, 120f, 110f, 206)]
    [InlineData(90f, 155.1f, 80f, 196)]
    [InlineData(140f, 120f, 140f, 180)]
    public void ScannerRowButtonFitsWidestTranslatedLabelAndPropagatesBounds(
        float remove, float moved, float failed, int expectedWidth)
    {
        const int rowLeft = 80;
        const int rowWidth = 1064;
        float widest = Math.Max(remove, Math.Max(moved, failed));

        int buttonWidth = MenuLayout.ScannerRowButtonWidth(remove, moved, failed);
        int buttonX = MenuLayout.ScannerRowButtonX(rowLeft, rowWidth, buttonWidth);
        int textWidth = MenuLayout.ScannerRowTextWidth(rowWidth, buttonWidth);

        Assert.Equal(expectedWidth, buttonWidth);
        Assert.True(buttonWidth >= widest + 40);
        Assert.Equal(rowLeft + rowWidth - 32, buttonX + buttonWidth);
        Assert.Equal(buttonX - 12, rowLeft + 16 + textWidth);
        Assert.Equal(buttonX - 28, rowLeft + textWidth);
    }

    [Theory]
    [InlineData(1280)]
    [InlineData(1366)]
    [InlineData(1600)]
    [InlineData(1920)]
    [InlineData(2560)]
    public void ScannerPanelEndsBeforeTheTitleBackSign(int screenWidth)
    {
        int backLeft = screenWidth - 246;
        (int x, int width) = MenuLayout.ScannerPanel(screenWidth, backLeft);
        Assert.True(x + width <= backLeft - 16);
        Assert.True(x >= 64);
        Assert.InRange(width, 900, 1200);
    }

    [Theory]
    [InlineData(1280, 40, 1200)]
    [InlineData(1600, 200, 1200)]
    public void ScannerPanelStaysCentredInASave(int screenWidth, int x, int width)
    {
        Assert.Equal((x, width), MenuLayout.ScannerPanel(screenWidth, null));
    }

    [Fact]
    public void ScannerRowTextWidthDoesNotGoNegative()
    {
        Assert.Equal(0, MenuLayout.ScannerRowTextWidth(200, 220));
    }
}
