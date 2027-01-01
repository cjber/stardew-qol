using System;

namespace StardewQol.Core;

public static class MenuLayout
{
    public const int ArrowWidth = 48;

    // Align with the date row while there is room for the label and the arrow's shadow.
    public static int RepeatArrowX(int labelX, float labelWidth, int dateArrowX) =>
        Math.Max(dateArrowX, labelX + (int)Math.Ceiling(labelWidth) + 16);

    // The span runs from the start of the left arrow to the start of the right one.
    public static int RepeatSpan(float widestOption) =>
        Math.Max(330, ArrowWidth + (int)Math.Ceiling(widestOption) + 24);

    public static int AddLabelX(int buttonX, float labelWidth) =>
        buttonX - (int)Math.Ceiling(labelWidth) - 5;

    /// <summary>The scanner panel's bounds: centred, and on the title screen kept clear of the game's own buttons at full width.</summary>
    /// <param name="titleZoom">The title screen's pixel zoom, or null when the scanner opens in a save.</param>
    public static (int X, int Y, int Width, int Height) ScannerPanel(int screenWidth, int screenHeight, int? titleZoom)
    {
        int width = Math.Min(1200, screenWidth - 64);
        int height = Math.Min(840, screenHeight - 64);
        int x = (screenWidth - width) / 2;
        int y = (screenHeight - height) / 2;
        if (titleZoom is not int zoom)
            return (x, y, width, height);

        // The Back sign is 66x27 art pixels, 16 from the right edge and 8 from the bottom. The gap covers its growth on hover.
        const int gap = 16;
        int right = screenWidth - (66 + 16) * zoom - gap;
        if (x + width <= right)
            return (x, y, width, height);
        if (right - width >= 64)
            return (right - width, y, width, height);
        // No room beside the sign: end above it, and start below the music and window buttons in the top corners.
        const int top = 68;
        return (x, top, width, Math.Min(height, screenHeight - (27 + 8) * zoom - gap - top));
    }

    public static int RescanWidth(float labelWidth) =>
        ScannerButtonWidth(labelWidth);

    // Row action and result buttons share one width across Remove, Moved and Failed so states stay aligned.
    public static int ScannerRowButtonWidth(float removeWidth, float movedWidth, float failedWidth) =>
        ScannerButtonWidth(Math.Max(removeWidth, Math.Max(movedWidth, failedWidth)));

    public static int ScannerRowButtonX(int rowLeft, int rowWidth, int buttonWidth) =>
        rowLeft + rowWidth - buttonWidth - 32;

    public static int ScannerRowTextWidth(int rowWidth, int buttonWidth) =>
        Math.Max(0, rowWidth - buttonWidth - 60);

    private static int ScannerButtonWidth(float labelWidth) =>
        Math.Max(180, (int)Math.Ceiling(labelWidth) + 40);
}
