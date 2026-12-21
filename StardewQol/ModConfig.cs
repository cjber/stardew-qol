using System;
using StardewModdingAPI;
using StardewModdingAPI.Utilities;
using StardewQol.Core;

namespace StardewQol;

public sealed class ModConfig
{
    public ReminderConfig Reminders { get; set; } = new();
    public FacingLockConfig FacingLock { get; set; } = new();
    public WorldAlmanacConfig WorldAlmanac { get; set; } = new();
    public CandyHuntConfig CandyHunt { get; set; } = new();
    public WeddingGuestsConfig WeddingGuests { get; set; } = new();
    public BriefingConfig Briefing { get; set; } = new();
    public ObsoleteScannerConfig ObsoleteScanner { get; set; } = new();

    /// <summary>Keeps every feature's keybinds usable after a hand edit or reset.</summary>
    public void Normalize()
    {
        Reminders ??= new ReminderConfig();
        FacingLock ??= new FacingLockConfig();
        WorldAlmanac ??= new WorldAlmanacConfig();
        CandyHunt ??= new CandyHuntConfig();
        CandyHunt.HuntSeconds = CandyHuntRules.NormalizeHuntSeconds(CandyHunt.HuntSeconds);
        CandyHunt.CandyGoal = CandyHuntRules.NormalizeCandyGoal(CandyHunt.CandyGoal);
        WeddingGuests ??= new WeddingGuestsConfig();
        Briefing ??= new BriefingConfig();
        ObsoleteScanner ??= new ObsoleteScannerConfig();
        ObsoleteScanner.IgnoredMods ??= Array.Empty<string>();

        Reminders.OpenMenuKey = ParseKey(Reminders.OpenMenuKey, ConfigDefaults.RemindersMenuKey);
        WorldAlmanac.OpenKey = ParseKey(WorldAlmanac.OpenKey, ConfigDefaults.AlmanacOpenKey);
        WorldAlmanac.CopySeedKey = ParseKey(WorldAlmanac.CopySeedKey, ConfigDefaults.AlmanacCopyKey);
        Briefing.OpenKey = ParseKey(Briefing.OpenKey, ConfigDefaults.BriefingOpenKey);
        ObsoleteScanner.OpenMenuKey = ParseKey(ObsoleteScanner.OpenMenuKey, ConfigDefaults.ScannerOpenMenuKey);
    }

    private static KeybindList ParseKey(KeybindList? key, string fallback) =>
        KeybindList.Parse(ConfigRules.MenuKeyOrDefault(key?.ToString(), fallback));
}

public sealed class ReminderConfig
{
    /// <summary>Whether the reminders menu and pop-ups are active.</summary>
    public bool Enabled { get; set; } = ConfigDefaults.RemindersEnabled;

    /// <summary>Opens the reminders menu.</summary>
    public KeybindList OpenMenuKey { get; set; } = KeybindList.Parse(ConfigDefaults.RemindersMenuKey);

    /// <summary>Also shows each reminder as a message in the bottom-left corner.</summary>
    public bool AlsoShowHudMessage { get; set; } = ConfigDefaults.AlsoShowHudMessage;

    /// <summary>Plays a sound when a reminder pops up.</summary>
    public bool PlaySound { get; set; } = ConfigDefaults.PlaySound;
}

public sealed class BriefingConfig
{
    /// <summary>Whether the farm briefing page is active.</summary>
    public bool Enabled { get; set; } = ConfigDefaults.BriefingEnabled;

    /// <summary>Opens the farm briefing page.</summary>
    public KeybindList OpenKey { get; set; } = KeybindList.Parse(ConfigDefaults.BriefingOpenKey);

    /// <summary>Opens the briefing by itself each morning once the player can move.</summary>
    public bool OpenEachMorning { get; set; } = ConfigDefaults.BriefingOpenEachMorning;
}

public sealed class FacingLockConfig
{
    /// <summary>Whether the facing lock is active.</summary>
    public bool Enabled { get; set; } = ConfigDefaults.FacingLockEnabled;

    /// <summary>Keyboard or mouse button that toggles the facing lock. Set to None to disable.</summary>
    public SButton ToggleKey { get; set; } = Enum.Parse<SButton>(ConfigDefaults.FacingToggleKey);

    /// <summary>Controller button that toggles the facing lock. Set to None to disable.</summary>
    public SButton ControllerToggleKey { get; set; } = Enum.Parse<SButton>(ConfigDefaults.FacingControllerToggleKey);

    /// <summary>Whether to show a small status label on the HUD while facing is locked.</summary>
    public bool ShowIndicator { get; set; } = ConfigDefaults.ShowFacingIndicator;

    /// <summary>Whether to show a HUD message when the lock changes.</summary>
    public bool ShowHudMessages { get; set; } = ConfigDefaults.ShowFacingHudMessages;
}

public sealed class WorldAlmanacConfig
{
    /// <summary>Whether the World Almanac page, item, recipe and keybinds are active.</summary>
    public bool Enabled { get; set; } = ConfigDefaults.WorldAlmanacEnabled;

    /// <summary>Opens the World Almanac page from anywhere in game.</summary>
    public KeybindList OpenKey { get; set; } = KeybindList.Parse(ConfigDefaults.AlmanacOpenKey);

    /// <summary>Copies the world seed to the clipboard.</summary>
    public KeybindList CopySeedKey { get; set; } = KeybindList.Parse(ConfigDefaults.AlmanacCopyKey);

    /// <summary>Show the world seed as a message when a save finishes loading.</summary>
    public bool ShowSeedOnLoad { get; set; } = ConfigDefaults.ShowSeedOnLoad;

    /// <summary>Teach every player the World Almanac crafting recipe.</summary>
    public bool TeachAlmanacRecipe { get; set; } = ConfigDefaults.TeachAlmanacRecipe;
}

public sealed class CandyHuntConfig
{
    /// <summary>Whether the Trick-or-Treat Candy Hunt runs the day before Spirit's Eve.</summary>
    public bool Enabled { get; set; } = ConfigDefaults.CandyHuntEnabled;

    /// <summary>Seconds you have to find the candies, from 15 to 900.</summary>
    public int HuntSeconds { get; set; } = ConfigDefaults.CandyHuntSeconds;

    /// <summary>Candies you must find to win, from 1 to 20.</summary>
    public int CandyGoal { get; set; } = ConfigDefaults.CandyHuntGoal;
}

public sealed class WeddingGuestsConfig
{
    /// <summary>Whether co-op players are seated at weddings and cheer.</summary>
    public bool Enabled { get; set; } = ConfigDefaults.WeddingGuestsEnabled;

    /// <summary>Whether guests emote and jump when the villagers celebrate after the vows.</summary>
    public bool Cheer { get; set; } = ConfigDefaults.WeddingGuestsCheer;
}

public sealed class ObsoleteScannerConfig
{
    /// <summary>Whether the scanner window, launch log and console commands are active.</summary>
    public bool Enabled { get; set; } = ConfigDefaults.ObsoleteScannerEnabled;

    /// <summary>Opens the scanner window, on the title screen or in a save.</summary>
    public KeybindList OpenMenuKey { get; set; } = KeybindList.Parse(ConfigDefaults.ScannerOpenMenuKey);

    /// <summary>Writes a warning to the SMAPI console at launch listing each mod that can be removed.</summary>
    public bool LogFindingsOnLaunch { get; set; } = ConfigDefaults.ScannerLogFindingsOnLaunch;

    /// <summary>Opens the scanner window once per launch on the title screen when it finds something.</summary>
    public bool OpenOnTitleWhenFound { get; set; } = ConfigDefaults.ScannerOpenOnTitleWhenFound;

    /// <summary>Unique IDs or Mods-relative folder paths to leave alone. Edit with obsolete_ignore or obsolete_unignore.</summary>
    public string[] IgnoredMods { get; set; } = Array.Empty<string>();
}
