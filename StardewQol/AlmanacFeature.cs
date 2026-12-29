using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using HarmonyLib;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewModdingAPI.Utilities;
using StardewQol.Core;
using StardewValley;
using StardewValley.Buildings;
using StardewValley.GameData.Objects;
using StardewValley.Menus;

namespace StardewQol;

/// <summary>The World Almanac item, page, seed message and world facts commands.</summary>
internal sealed class AlmanacFeature
{
    /// <summary>New-game choices captured just before the game clears them; written into the save when it is first created.</summary>
    private static RecordedOptions? pendingNewGame;
    private static bool recordNewGameOptions;

    private readonly ModEntry mod;
    private bool? appliedEnabled;

    public AlmanacFeature(ModEntry mod)
    {
        this.mod = mod;
        recordNewGameOptions = mod.Config.WorldAlmanac.Enabled;
    }

    private WorldAlmanacConfig Config => mod.Config.WorldAlmanac;

    internal void Register(Harmony harmony)
    {
        // SMAPI has no event between choosing the advanced options and Game1.loadForNewGame clearing them,
        // so this prefix captures the choices before the game forgets them.
        harmony.Patch(
            AccessTools.Method(typeof(Game1), nameof(Game1.loadForNewGame)),
            prefix: new HarmonyMethod(typeof(AlmanacFeature), nameof(BeforeLoadForNewGame)));
    }

    internal void RegisterEvents()
    {
        var helper = mod.Helper;
        helper.Events.Content.AssetRequested += OnAssetRequested;
        helper.Events.GameLoop.SaveCreating += OnSaveCreating;
        helper.Events.GameLoop.SaveLoaded += OnSaveLoaded;
        helper.Events.GameLoop.ReturnedToTitle += (_, _) => pendingNewGame = null;
        helper.Events.Input.ButtonsChanged += OnButtonsChanged;
        helper.Events.Input.ButtonPressed += OnButtonPressed;
        helper.ConsoleCommands.Add("world_info", mod.T(TranslationKeys.CommandDescription), OnWorldInfoCommand);
    }

    internal void OnEnabledChanged()
    {
        recordNewGameOptions = Config.Enabled;
        if (!Config.Enabled)
            pendingNewGame = null;
        // The item, recipe and texture are added in AssetRequested, so switching the feature live must reload them.
        if (appliedEnabled is bool previous && previous != Config.Enabled)
        {
            mod.Helper.GameContent.InvalidateCache(AlmanacData.TextureAsset);
            mod.Helper.GameContent.InvalidateCache("Data/Objects");
            mod.Helper.GameContent.InvalidateCache("Data/CraftingRecipes");
        }
        appliedEnabled = Config.Enabled;
    }

    /// <summary>The game reads the advanced options here for a new farm, then clears the ones it does not save.</summary>
    private static void BeforeLoadForNewGame(bool loadedGame)
    {
        if (loadedGame || !recordNewGameOptions)
            return;
        // The seed is filled in at SaveCreating, once a seed typed into Advanced Options has become the world's ID.
        pendingNewGame = new RecordedOptions(
            0,
            Game1.bundleType == Game1.BundleType.Remixed,
            Game1.game1.GetNewGameOption<bool>("YearOneCompletable"),
            Game1.startingCabins,
            Game1.cabinsSeparate);
    }

    private void OnSaveCreating(object? sender, SaveCreatingEventArgs e)
    {
        if (!Config.Enabled || pendingNewGame is null)
            return;
        var recorded = pendingNewGame with { Seed = Game1.uniqueIDForThisGame };
        var modData = Game1.getFarm().modData;
        foreach (var (key, value) in recorded.ToModData())
            modData[key] = value;
        pendingNewGame = null;
        mod.Monitor.Log(Strings().Format(TranslationKeys.LogRecorded, recorded.Seed), LogLevel.Trace);
    }

    private void OnSaveLoaded(object? sender, SaveLoadedEventArgs e)
    {
        if (!Config.Enabled || Game1.player is null)
            return;
        TeachRecipeIfNeeded();
        if (ConfigRules.ShouldShowSeedOnLoad(Config.ShowSeedOnLoad, playerLoaded: true))
            Game1.addHUDMessage(new HUDMessage(WorldInfo.SeedMessage(Game1.uniqueIDForThisGame, Strings())) { noIcon = true });
    }

    internal void TeachRecipeIfNeeded()
    {
        if (!Config.Enabled || Game1.player is null)
            return;
        var alreadyKnown = Game1.player.craftingRecipes.ContainsKey(AlmanacData.RecipeKey);
        if (!ConfigRules.ShouldTeachRecipe(Config.TeachAlmanacRecipe, alreadyKnown))
            return;
        Game1.player.craftingRecipes.Add(AlmanacData.RecipeKey, 0);
    }

    private void OnAssetRequested(object? sender, AssetRequestedEventArgs e)
    {
        if (!Config.Enabled)
            return;
        if (e.NameWithoutLocale.IsEquivalentTo(AlmanacData.TextureAsset))
            e.LoadFromModFile<Texture2D>(AlmanacData.TextureFile, AssetLoadPriority.Exclusive);
        else if (e.NameWithoutLocale.IsEquivalentTo("Data/Objects"))
            e.Edit(asset => asset.AsDictionary<string, ObjectData>().Data[AlmanacData.ItemId] = new ObjectData
            {
                Name = AlmanacData.ItemId,
                DisplayName = mod.T(TranslationKeys.ItemName),
                Description = mod.T(TranslationKeys.ItemDescription),
                Type = "Basic",
                Category = 0,
                Price = 25,
                Texture = AlmanacData.TextureAsset,
                SpriteIndex = 0,
                Edibility = -300,
            });
        else if (e.NameWithoutLocale.IsEquivalentTo("Data/CraftingRecipes"))
            // Field 4 is the unlock rule: null leaves learning to the mod. Field 3 marks it as an object, not a big craftable.
            e.Edit(asset => asset.AsDictionary<string, string>().Data[AlmanacData.RecipeKey] = AlmanacData.RecipeData);
    }

    private void OnButtonsChanged(object? sender, ButtonsChangedEventArgs e)
    {
        if (!Config.Enabled)
            return;
        var state = CurrentInteractionState();
        if (InteractionRules.ShouldOpenAlmanac(state, Config.OpenKey.JustPressed()))
        {
            OpenAlmanac();
            return;
        }
        if (InteractionRules.ShouldCopySeed(state, Config.CopySeedKey.JustPressed()))
            CopySeed();
    }

    private void OnButtonPressed(object? sender, ButtonPressedEventArgs e)
    {
        if (!Config.Enabled)
            return;
        if (!InteractionRules.ShouldUseAlmanac(
                CurrentInteractionState(),
                e.Button.IsActionButton(),
                Game1.player?.ActiveObject?.QualifiedItemId,
                AlmanacData.QualifiedItemId))
            return;
        mod.Helper.Input.Suppress(e.Button);
        OpenAlmanac();
    }

    private void OnWorldInfoCommand(string name, string[] args)
    {
        if (!Config.Enabled)
        {
            mod.Monitor.Log(mod.T("feature.disabled", new { feature = mod.T("feature.almanac") }), LogLevel.Warn);
            return;
        }
        if (!Context.IsWorldReady)
        {
            mod.Monitor.Log(mod.T(TranslationKeys.CommandLoadFirst), LogLevel.Info);
            return;
        }
        if (CurrentPlayer() is null)
        {
            mod.Monitor.Log(mod.T(TranslationKeys.CommandNoPlayer), LogLevel.Info);
            return;
        }
        foreach (var line in WorldInfo.Lines(CurrentFacts(), Strings()))
            mod.Monitor.Log($"{line.Label}: {line.Value}", LogLevel.Info);
    }

    private void OpenAlmanac()
    {
        if (!Config.Enabled || CurrentPlayer() is null)
            return;
        Game1.playSound("bigSelect");
        Game1.activeClickableMenu = new AlmanacLetterMenu(WorldInfo.LetterText(CurrentFacts(), Strings()));
    }

    /// <summary>The vanilla letter page with its close button kept inside the UI viewport.</summary>
    private sealed class AlmanacLetterMenu : LetterViewerMenu
    {
        public AlmanacLetterMenu(string text)
            : base(text)
        {
            this.FitCloseButton();
        }

        public override void gameWindowSizeChanged(Rectangle oldBounds, Rectangle newBounds)
        {
            base.gameWindowSizeChanged(oldBounds, newBounds);
            this.FitCloseButton();
        }

        private void FitCloseButton()
        {
            if (upperRightCloseButton is null)
                return;
            // The native 12px sprite grows from 4x to 4.5x on hover. Leave one game pixel on each side.
            const int margin = Game1.pixelZoom;
            var bounds = upperRightCloseButton.bounds;
            bounds.X = Math.Clamp(xPositionOnScreen + width - 36, margin, Math.Max(margin, Game1.uiViewport.Width - bounds.Width - margin));
            bounds.Y = Math.Clamp(yPositionOnScreen - 8, margin, Math.Max(margin, Game1.uiViewport.Height - bounds.Height - margin));
            upperRightCloseButton.bounds = bounds;
        }
    }

    private void CopySeed()
    {
        var seed = Game1.uniqueIDForThisGame;
        var copied = false;
        try
        {
            copied = DesktopClipboard.SetText(seed.ToString(CultureInfo.InvariantCulture));
        }
        catch (Exception ex)
        {
            mod.Monitor.Log(mod.T(TranslationKeys.LogCopyFailed, new { error = ex.Message }), LogLevel.Warn);
        }
        Game1.addHUDMessage(new HUDMessage(WorldInfo.CopyMessage(copied, seed, Strings())) { noIcon = true });
        if (copied)
            Game1.playSound("dwoop");
    }

    private WorldFacts CurrentFacts()
    {
        var farm = Game1.getFarm();
        var player = CurrentPlayer()!;
        var modData = farm.modData.Pairs.ToDictionary(p => p.Key, p => p.Value);
        return new WorldFacts(
            player.farmName.Value,
            FarmTypeDisplayName(),
            Game1.uniqueIDForThisGame,
            Game1.UseLegacyRandom,
            Game1.netWorldState.Value.ShuffleMineChests == Game1.MineChestType.Remixed,
            Game1.spawnMonstersAtNight,
            player.difficultyModifier,
            BundlesMatchDefault(),
            farm.buildings.Count(b => b.GetIndoors() is StardewValley.Locations.Cabin),
            RecordedOptions.FromModData(modData, Game1.uniqueIDForThisGame));
    }

    private static Farmer? CurrentPlayer() => Game1.MasterPlayer ?? Game1.player;

    private static InteractionState CurrentInteractionState() => new(
        WorldReady: Context.IsWorldReady,
        PlayerFree: Context.IsPlayerFree,
        PlayerLoaded: Game1.player is not null,
        ChatActive: Game1.IsChatting,
        EventUp: Game1.eventUp,
        MenuOpen: Game1.activeClickableMenu is not null,
        MinigameActive: Game1.currentMinigame is not null);

    private string FarmTypeDisplayName()
    {
        var key = Game1.GetFarmTypeKey();
        if (FarmTypeName.BuiltInTooltipKey(Game1.whichFarm) is string tooltipKey)
        {
            // The English almanac uses the short name, e.g. "Standard" instead of "Standard Farm".
            if (LocalizedContentManager.CurrentLanguageCode == LocalizedContentManager.LanguageCode.en)
                return key;

            string path = $@"Strings\UI:{tooltipKey}";
            string? tooltip = Game1.content.LoadStringReturnNullIfNotFound(path, localeFallback: false);
            if (string.IsNullOrWhiteSpace(tooltip))
                mod.Monitor.Log($"Missing farm type translation '{path}' for '{LocalizedContentManager.CurrentLanguageString}'.", LogLevel.Warn);
            return FarmTypeName.FromTooltip(tooltip, key);
        }

        try
        {
            var farmType = DataLoader.AdditionalFarms(Game1.content)?.FirstOrDefault(t => t.Id == key);
            if (farmType is not null
                && FarmTypeName.TryParseTooltipPath(farmType.TooltipStringPath, out var assetName, out var entryKey))
            {
                var entries = mod.Helper.GameContent.Load<Dictionary<string, string>>(assetName);
                if (entries.TryGetValue(entryKey, out var tooltip))
                    return FarmTypeName.FromTooltip(tooltip, key);
            }
        }
        catch (Exception ex)
        {
            mod.Monitor.Log($"Could not read the display name for farm type '{key}': {ex.Message}", LogLevel.Debug);
        }
        return key;
    }

    /// <summary>Normal bundles are copied verbatim from Data/Bundles at creation; remixed ones are generated.</summary>
    private static bool? BundlesMatchDefault()
    {
        Dictionary<string, string> defaults = DataLoader.Bundles(Game1.content);
        return WorldInfo.BundlesMatchDefault(Game1.netWorldState.Value.BundleData, defaults);
    }

    private IWorldStrings Strings() => new SmapiWorldStrings(mod.Helper.Translation);

    private sealed class SmapiWorldStrings : IWorldStrings
    {
        private readonly ITranslationHelper translations;

        public SmapiWorldStrings(ITranslationHelper translations)
        {
            this.translations = translations;
        }

        public string Get(string key) => translations.Get(key).ToString();
    }
}
