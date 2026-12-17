using System;
using HarmonyLib;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewModdingAPI.Utilities;
using StardewQol.Core;
using StardewValley;

namespace StardewQol;

public sealed class ModEntry : Mod
{
    internal ModConfig Config { get; private set; } = new();
    internal ReminderFeature Reminders { get; private set; } = null!;
    internal FacingFeature FacingLock { get; private set; } = null!;
    internal AlmanacFeature WorldAlmanac { get; private set; } = null!;

    internal static GameDate Today => new(Game1.year, Game1.seasonIndex, Game1.dayOfMonth);

    public override void Entry(IModHelper helper)
    {
        Config = helper.ReadConfig<ModConfig>();
        Config.Normalize();

        Reminders = new ReminderFeature(this);
        FacingLock = new FacingFeature(this);
        WorldAlmanac = new AlmanacFeature(this);

        helper.Events.GameLoop.GameLaunched += OnGameLaunched;
        helper.Events.GameLoop.SaveLoaded += OnSaveLoaded;

        var harmony = new Harmony(ModManifest.UniqueID);
        FacingLock.Register(harmony);
        WorldAlmanac.Register(harmony);

        Reminders.RegisterEvents();
        FacingLock.RegisterEvents();
        WorldAlmanac.RegisterEvents();

        ApplyConfig();
    }

    internal string T(string key, object? tokens = null) =>
        tokens is null ? Helper.Translation.Get(key).ToString() : Helper.Translation.Get(key, tokens).ToString();

    private void OnSaveLoaded(object? sender, SaveLoadedEventArgs e)
    {
        Config = Helper.ReadConfig<ModConfig>();
        Config.Normalize();
        ApplyConfig();
    }

    private void ApplyConfig()
    {
        Reminders.OnEnabledChanged();
        FacingLock.OnEnabledChanged();
        WorldAlmanac.OnEnabledChanged();
    }

    private void OnGameLaunched(object? sender, GameLaunchedEventArgs e)
    {
        var api = Helper.ModRegistry.GetApi<IGenericModConfigMenuApi>("spacechase0.GenericModConfigMenu");
        if (api is null)
            return;

        api.Register(
            ModManifest,
            reset: () =>
            {
                Config = new ModConfig();
                Config.Normalize();
                ApplyConfig();
            },
            save: () =>
            {
                Config.Normalize();
                Helper.WriteConfig(Config);
                ApplyConfig();
            });

        api.AddSectionTitle(ModManifest, () => T("gmcm.section.reminders"));
        api.AddBoolOption(
            ModManifest,
            () => Config.Reminders.Enabled,
            value =>
            {
                Config.Reminders.Enabled = value;
                Reminders.OnEnabledChanged();
            },
            () => T("gmcm.enabled.name"),
            () => T("gmcm.enabled.tooltip"),
            "reminders-enabled");
        api.AddKeybindList(
            ModManifest,
            () => Config.Reminders.OpenMenuKey,
            value => Config.Reminders.OpenMenuKey = value,
            () => T("gmcm.menu_key.name"),
            () => T("gmcm.menu_key.tooltip"),
            "reminders-menu-key");
        api.AddBoolOption(
            ModManifest,
            () => Config.Reminders.AlsoShowHudMessage,
            value => Config.Reminders.AlsoShowHudMessage = value,
            () => T("gmcm.hud_message.name"),
            () => T("gmcm.hud_message.tooltip"),
            "reminders-hud-message");
        api.AddBoolOption(
            ModManifest,
            () => Config.Reminders.PlaySound,
            value => Config.Reminders.PlaySound = value,
            () => T("gmcm.play_sound.name"),
            () => T("gmcm.play_sound.tooltip"),
            "reminders-play-sound");

        api.AddSectionTitle(ModManifest, () => T("gmcm.section.facing"));
        api.AddBoolOption(
            ModManifest,
            () => Config.FacingLock.Enabled,
            value =>
            {
                Config.FacingLock.Enabled = value;
                FacingLock.OnEnabledChanged();
            },
            () => T("gmcm.enabled.name"),
            () => T("gmcm.enabled.tooltip"),
            "facing-enabled");
        api.AddKeybind(
            ModManifest,
            () => Config.FacingLock.ToggleKey,
            value => Config.FacingLock.ToggleKey = value,
            () => T(FacingText.ConfigToggleKeyName),
            () => T(FacingText.ConfigToggleKeyTooltip),
            "facing-toggle-key");
        api.AddKeybind(
            ModManifest,
            () => Config.FacingLock.ControllerToggleKey,
            value => Config.FacingLock.ControllerToggleKey = value,
            () => T(FacingText.ConfigControllerToggleKeyName),
            () => T(FacingText.ConfigControllerToggleKeyTooltip),
            "facing-controller-toggle-key");
        api.AddBoolOption(
            ModManifest,
            () => Config.FacingLock.ShowIndicator,
            value => Config.FacingLock.ShowIndicator = value,
            () => T(FacingText.ConfigShowIndicatorName),
            () => T(FacingText.ConfigShowIndicatorTooltip),
            "facing-show-indicator");
        api.AddBoolOption(
            ModManifest,
            () => Config.FacingLock.ShowHudMessages,
            value => Config.FacingLock.ShowHudMessages = value,
            () => T(FacingText.ConfigShowHudMessagesName),
            () => T(FacingText.ConfigShowHudMessagesTooltip),
            "facing-show-hud-messages");

        api.AddSectionTitle(ModManifest, () => T("gmcm.section.almanac"));
        api.AddBoolOption(
            ModManifest,
            () => Config.WorldAlmanac.Enabled,
            value =>
            {
                Config.WorldAlmanac.Enabled = value;
                WorldAlmanac.OnEnabledChanged();
            },
            () => T("gmcm.enabled.name"),
            () => T("gmcm.enabled.tooltip"),
            "almanac-enabled");
        api.AddKeybindList(
            ModManifest,
            () => Config.WorldAlmanac.OpenKey,
            value => Config.WorldAlmanac.OpenKey = value,
            () => T(TranslationKeys.ConfigOpenKeyName),
            () => T(TranslationKeys.ConfigOpenKeyTooltip),
            "almanac-open-key");
        api.AddKeybindList(
            ModManifest,
            () => Config.WorldAlmanac.CopySeedKey,
            value => Config.WorldAlmanac.CopySeedKey = value,
            () => T(TranslationKeys.ConfigCopyKeyName),
            () => T(TranslationKeys.ConfigCopyKeyTooltip),
            "almanac-copy-key");
        api.AddBoolOption(
            ModManifest,
            () => Config.WorldAlmanac.ShowSeedOnLoad,
            value => Config.WorldAlmanac.ShowSeedOnLoad = value,
            () => T(TranslationKeys.ConfigShowSeedName),
            () => T(TranslationKeys.ConfigShowSeedTooltip),
            "almanac-show-seed");
        api.AddBoolOption(
            ModManifest,
            () => Config.WorldAlmanac.TeachAlmanacRecipe,
            value =>
            {
                Config.WorldAlmanac.TeachAlmanacRecipe = value;
                WorldAlmanac.TeachRecipeIfNeeded();
            },
            () => T(TranslationKeys.ConfigTeachRecipeName),
            () => T(TranslationKeys.ConfigTeachRecipeTooltip),
            "almanac-teach-recipe");
    }
}
