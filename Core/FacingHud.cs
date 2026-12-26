using System;

namespace StardewQol.Core;

/// <summary>Decides which HUD elements to show from the configuration and lock state.</summary>
public static class FacingHud
{
    public static bool ShouldDrawBadge(bool showIndicator, bool isLocked, bool worldReady) =>
        showIndicator && isLocked && worldReady;

    public static bool ShouldShowToggleMessage(bool showHudMessages) => showHudMessages;

    /// <summary>The badge's left margin and default top margin in UI pixels.</summary>
    public const int BadgeMargin = 16;

    // The box vanilla's Toolbar.draw paints: 800x96, centred on the screen.
    private const int ToolbarWidth = 800;
    private const int ToolbarHeight = 96;
    private const int BadgeGap = 8;

    // Vanilla's floor number box spans y=4..72 in world pixels, with up to 10 px more for language fonts.
    private const int FloorNumberBottom = 82;

    /// <summary>
    /// The badge's top edge in UI pixels: the screen margin, or just below a toolbar at the top of the screen that
    /// would cover it, or just below a floor number when one is drawn, whichever is lower.
    /// </summary>
    public static int BadgeY(
        int badgeWidth,
        int screenWidth,
        bool toolbarAtTop,
        int toolbarTop,
        bool floorNumberShown,
        float worldToUiScale)
    {
        bool covered = toolbarAtTop && BadgeMargin + badgeWidth > (screenWidth - ToolbarWidth) / 2;
        int y = covered ? toolbarTop + ToolbarHeight + BadgeGap : BadgeMargin;
        if (floorNumberShown)
            y = Math.Max(y, (int)Math.Ceiling(FloorNumberBottom * worldToUiScale) + BadgeGap);
        return y;
    }
}
