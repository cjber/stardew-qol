namespace StardewQol.Core;

/// <summary>Rules for keeping stored settings usable.</summary>
public static class ConfigRules
{
    /// <summary>Restores <paramref name="fallback"/> when the configured keybind is blank.</summary>
    public static string MenuKeyOrDefault(string? key, string fallback) =>
        string.IsNullOrWhiteSpace(key) ? fallback : key.Trim();

    public static bool ShouldShowSeedOnLoad(bool settingEnabled, bool playerLoaded) =>
        settingEnabled && playerLoaded;

    public static bool ShouldTeachRecipe(bool settingEnabled, bool alreadyKnown) =>
        settingEnabled && !alreadyKnown;
}
