namespace StardewQol.Core;

/// <summary>Decides which HUD elements to show from the configuration and lock state.</summary>
public static class FacingHud
{
    public static bool ShouldDrawBadge(bool showIndicator, bool isLocked, bool worldReady) =>
        showIndicator && isLocked && worldReady;

    public static bool ShouldShowToggleMessage(bool showHudMessages) => showHudMessages;
}
