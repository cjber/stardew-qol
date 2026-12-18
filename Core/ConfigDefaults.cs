namespace StardewQol.Core;

/// <summary>Default values for the settings listed in the README.</summary>
public static class ConfigDefaults
{
    public const bool RemindersEnabled = true;
    public const string RemindersMenuKey = "F7";
    public const bool AlsoShowHudMessage = false;
    public const bool PlaySound = true;

    public const bool FacingLockEnabled = true;
    public const string FacingToggleKey = "F8";
    public const string FacingControllerToggleKey = "LeftStick";
    public const bool ShowFacingIndicator = true;
    public const bool ShowFacingHudMessages = true;

    public const bool CandyHuntEnabled = true;
    public const int CandyHuntSeconds = 180;
    public const int CandyHuntGoal = 6;

    public const bool WorldAlmanacEnabled = true;
    public const string AlmanacOpenKey = "F6";
    public const string AlmanacCopyKey = "F9";
    public const bool ShowSeedOnLoad = true;
    public const bool TeachAlmanacRecipe = true;

    public const bool WeddingGuestsEnabled = true;
    public const bool WeddingGuestsCheer = true;

    public const bool BriefingEnabled = true;
    public const string BriefingOpenKey = "F5";
    public const bool BriefingOpenEachMorning = false;

    public const bool ObsoleteScannerEnabled = true;
    public const string ScannerOpenMenuKey = "F10";
    public const bool ScannerLogFindingsOnLaunch = true;
    public const bool ScannerOpenOnTitleWhenFound = true;
}
