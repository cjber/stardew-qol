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
