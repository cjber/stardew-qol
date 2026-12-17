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

    /// <summary>Keeps every feature's keybinds usable after a hand edit or reset.</summary>
    public void Normalize()
    {
        Reminders ??= new ReminderConfig();
        FacingLock ??= new FacingLockConfig();
        WorldAlmanac ??= new WorldAlmanacConfig();

        Reminders.OpenMenuKey = ParseKey(Reminders.OpenMenuKey, ConfigDefaults.RemindersMenuKey);
        WorldAlmanac.OpenKey = ParseKey(WorldAlmanac.OpenKey, ConfigDefaults.AlmanacOpenKey);
        WorldAlmanac.CopySeedKey = ParseKey(WorldAlmanac.CopySeedKey, ConfigDefaults.AlmanacCopyKey);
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
