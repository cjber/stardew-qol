using System;

namespace StardewQol.Core;

/// <summary>Decides which HUD elements to show from the configuration and lock state.</summary>
public static class FacingHud
{
    public static bool ShouldDrawBadge(bool showIndicator, bool isLocked, bool worldReady) =>
        showIndicator && isLocked && worldReady;

    public static bool ShouldShowToggleMessage(bool showHudMessages) => showHudMessages;

    // The badge's default distance from the top left corner, in UI pixels.
    private const int BadgeMargin = 16;
    private const int BadgeGap = 8;

    // The box vanilla's Toolbar.draw paints: 800x96, centred on the screen.
    private const int ToolbarWidth = 800;
    private const int ToolbarHeight = 96;

    // Vanilla's floor number box in world pixels. It ends 32 px right of the text's own width, and at y=72 with up to
    // 10 px more for language fonts.
    private const int FloorNumberPadding = 32;
    private const int FloorNumberBottom = 82;

    /// <summary>
    /// The badge's top left corner in UI pixels: the screen corner, or beside the floor number when one is drawn there.
    /// When a toolbar at the top of the screen would cover that, it is below the toolbar and the floor number instead.
    /// </summary>
    /// <param name="floorNumberWidth">The floor number's text width in world pixels, or null when none is drawn.</param>
    public static (int X, int Y) BadgePosition(
        int badgeWidth,
        int screenWidth,
        bool toolbarAtTop,
        int toolbarTop,
        int? floorNumberWidth,
        float worldToUiScale)
    {
        int ClearOf(int worldPixels) => (int)Math.Ceiling(worldPixels * worldToUiScale) + BadgeGap;

        int x = floorNumberWidth is int width ? Math.Max(BadgeMargin, ClearOf(width + FloorNumberPadding)) : BadgeMargin;
        if (!toolbarAtTop || x + badgeWidth <= (screenWidth - ToolbarWidth) / 2)
            return (x, BadgeMargin);

        int y = toolbarTop + ToolbarHeight + BadgeGap;
        return (BadgeMargin, floorNumberWidth is null ? y : Math.Max(y, ClearOf(FloorNumberBottom)));
    }
}
