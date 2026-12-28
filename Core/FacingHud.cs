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

    // Vanilla's floor number box ends at y=72 in world pixels, with up to 10 px more for language fonts.
    private const int FloorNumberBottom = 82;

    /// <summary>
    /// The badge's top left corner in UI pixels: the screen corner, or beside the floor number when one is drawn there.
    /// When a toolbar at the top of the screen would cover that, it is below the toolbar and the floor number instead.
    /// When a tutorial menu would cover the badge, it moves beside the tutorial on the right.
    /// </summary>
    /// <param name="floorNumberRight">The floor number's right edge in world pixels, or null when none is drawn.</param>
    /// <param name="tutorialBounds">The active movement tutorial's bounds in UI pixels, or null when none is drawn.</param>
    public static (int X, int Y) BadgePosition(
        int badgeWidth,
        int badgeHeight,
        int screenWidth,
        bool toolbarAtTop,
        int toolbarTop,
        int? floorNumberRight,
        float worldToUiScale,
        (int X, int Y, int Width, int Height)? tutorialBounds = null)
    {
        int ClearOf(int worldPixels) => (int)Math.Ceiling(worldPixels * worldToUiScale) + BadgeGap;

        int ClearTutorial(int left, int top)
        {
            if (tutorialBounds is (int x, int y, int width, int height)
                && left < x + width && left + badgeWidth > x
                && top < y + height && top + badgeHeight > y)
                return x + width + BadgeGap;

            return left;
        }

        int x = floorNumberRight is int right ? Math.Max(BadgeMargin, ClearOf(right)) : BadgeMargin;
        x = ClearTutorial(x, BadgeMargin);
        if (!toolbarAtTop || x + badgeWidth <= (screenWidth - ToolbarWidth) / 2)
            return (x, BadgeMargin);

        int y = toolbarTop + ToolbarHeight + BadgeGap;
        if (floorNumberRight is not null)
            y = Math.Max(y, ClearOf(FloorNumberBottom));
        x = ClearTutorial(BadgeMargin, y);
        return (x, y);
    }
}
