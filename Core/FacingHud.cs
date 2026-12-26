namespace StardewQol.Core;

/// <summary>Decides which HUD elements to show from the configuration and lock state.</summary>
public static class FacingHud
{
    public static bool ShouldDrawBadge(bool showIndicator, bool isLocked, bool worldReady) =>
        showIndicator && isLocked && worldReady;

    public static bool ShouldShowToggleMessage(bool showHudMessages) => showHudMessages;

    /// <summary>The badge's distance from the left and top edges of the screen.</summary>
    public const int BadgeMargin = 16;

    // The box vanilla's Toolbar.draw paints: 800x96, centred on the screen.
    private const int ToolbarWidth = 800;
    private const int ToolbarHeight = 96;
    private const int ToolbarGap = 8;

    /// <summary>The badge's top edge: the screen margin, or just below a toolbar at the top of the screen that would cover it.</summary>
    public static int BadgeY(int badgeWidth, int screenWidth, bool toolbarAtTop, int toolbarTop)
    {
        bool covered = toolbarAtTop && BadgeMargin + badgeWidth > (screenWidth - ToolbarWidth) / 2;
        return covered ? toolbarTop + ToolbarHeight + ToolbarGap : BadgeMargin;
    }
}
