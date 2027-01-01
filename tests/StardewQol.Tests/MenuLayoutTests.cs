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
    [InlineData(1280, 720)]
    [InlineData(1366, 768)]
    [InlineData(1440, 900)]
    [InlineData(1525, 900)]
    [InlineData(1526, 900)]
    [InlineData(1600, 900)]
    [InlineData(1920, 1080)]
    [InlineData(2560, 1440)]
    public void ScannerPanelKeepsItsWidthAndClearsTheTitleButtons(int screenWidth, int screenHeight)
    {
        (int x, int y, int width, int height) = MenuLayout.ScannerPanel(screenWidth, screenHeight, titleZoom: 3);

        Assert.Equal(1200, width);
        Assert.True(height >= 136 + 2 * 144 + 100, "two rows fit between the header and the buttons");
        var panel = new CandyArea(x, y, width, height);
        var close = new CandyArea(x + width - 36, y - 8, 48, 48);
        // The Back sign at its hover size, the music button and the window button.
        foreach (CandyArea button in new[]
        {
            new CandyArea(screenWidth - 246 - 9, screenHeight - 105 - 4, 198 + 18, 81 + 8),
            new CandyArea(16, 16, 36, 36),
            new CandyArea(screenWidth - 52, 16, 36, 36),
        })
        {
            Assert.False(Overlaps(panel, button), $"panel {panel} covers {button}");
            Assert.False(Overlaps(close, button), $"close button {close} covers {button}");
        }
    }

    private static bool Overlaps(CandyArea a, CandyArea b) =>
        a.X < b.X + b.Width && b.X < a.X + a.Width && a.Y < b.Y + b.Height && b.Y < a.Y + a.Height;

    [Theory]
    [InlineData(1280, 720, 40, 32, 1200, 656)]
    [InlineData(1600, 900, 200, 32, 1200, 836)]
    public void ScannerPanelStaysCentredInASave(int screenWidth, int screenHeight, int x, int y, int width, int height)
    {
        Assert.Equal((x, y, width, height), MenuLayout.ScannerPanel(screenWidth, screenHeight, titleZoom: null));
    }

    [Fact]
    public void ScannerRowTextWidthDoesNotGoNegative()
    {
        Assert.Equal(0, MenuLayout.ScannerRowTextWidth(200, 220));
    }
}
