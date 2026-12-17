using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.Menus;
using StardewValley.TerrainFeatures;

namespace StardewQol.Capture;

/// <summary>Test-only SMAPI mod that loads a fixed save, stages real game scenes, runs smoke checks and takes screenshots on Xvfb.</summary>
public sealed class CaptureMod : Mod
{
    private readonly string? saveSlot = Environment.GetEnvironmentVariable("SQ_CAPTURE_SAVE");
    private readonly string? outputDir = Environment.GetEnvironmentVariable("SQ_CAPTURE_OUT");
    private readonly string mode = Environment.GetEnvironmentVariable("SQ_MODE") ?? "capture";

    private bool loadRequested;
    private bool saveLoaded;
    private int step;
    private DateTime stepAt;
    private Point origin;
    private MethodInfo? overrideButton;
    private SButton heldButton = SButton.None;
    private bool smokeFailed;

    public override void Entry(IModHelper helper)
    {
        helper.Events.GameLoop.GameLaunched += (_, _) => this.Monitor.Log($"harness started mode={this.mode} save={this.saveSlot ?? "none"}", LogLevel.Info);
        helper.Events.GameLoop.SaveLoaded += (_, _) =>
        {
            this.saveLoaded = true;
            this.step = 0;
            this.stepAt = DateTime.UtcNow + TimeSpan.FromSeconds(5);
            this.Monitor.Log($"save loaded; location={Game1.currentLocation?.NameOrUniqueName} tile={Game1.player.TilePoint.X},{Game1.player.TilePoint.Y}", LogLevel.Info);
        };
        helper.Events.GameLoop.UpdateTicked += (_, _) => this.OnUpdateTicked();
        helper.Events.GameLoop.UpdateTicked += (_, _) => this.ApplyHeldInput();
    }

    private void OnUpdateTicked()
    {
        if (!this.loadRequested && this.saveSlot is not null && Game1.activeClickableMenu is TitleMenu)
        {
            this.loadRequested = true;
            this.Monitor.Log($"loading save {this.saveSlot}", LogLevel.Info);
            Game1.exitActiveMenu();
            SaveGame.Load(this.saveSlot);
            return;
        }

        if (!this.saveLoaded || DateTime.UtcNow < this.stepAt)
            return;

        try
        {
            if (this.mode == "smoke")
                this.RunSmokeStep();
            else
                this.RunCaptureStep();
        }
        catch (Exception ex)
        {
            this.Monitor.Log($"harness step {this.step} failed: {ex}", LogLevel.Error);
            Environment.Exit(1);
        }
    }

    private void RunCaptureStep()
    {
        switch (this.step)
        {
            case 0:
                this.PrepareWorld();
                this.ClearHudMessages();
                Game1.warpFarmer("Forest", 30, 17, 1);
                Game1.player.FacingDirection = 1;
                this.step = 1;
                this.stepAt = DateTime.UtcNow + TimeSpan.FromSeconds(4);
                break;
            case 1:
                this.ClearHudMessages();
                this.TriggerCommand("reminder_add spring 4 Harvest the parsnips and replant before the rain");
                this.step = 2;
                this.stepAt = DateTime.UtcNow + TimeSpan.FromSeconds(4);
                break;
            case 2:
                this.TakeScreenshot("reminder-popup");
                this.step = 3;
                this.stepAt = DateTime.UtcNow + TimeSpan.FromSeconds(2);
                break;
            case 3:
                this.DismissDialogue();
                this.AddUpcomingReminders();
                this.TriggerCommand("reminder_menu");
                this.step = 4;
                this.stepAt = DateTime.UtcNow + TimeSpan.FromSeconds(2);
                break;
            case 4:
                this.TakeScreenshot("reminders-menu");
                this.step = 5;
                this.stepAt = DateTime.UtcNow + TimeSpan.FromSeconds(2);
                break;
            case 5:
                this.CloseMenu();
                this.PrepareAlmanacScene();
                this.step = 6;
                this.stepAt = DateTime.UtcNow + TimeSpan.FromSeconds(4);
                break;
            case 6:
                this.ClearHudMessages();
                this.Monitor.Log($"before almanac key: location={Game1.currentLocation?.NameOrUniqueName} tile={Game1.player.TilePoint.X},{Game1.player.TilePoint.Y} free={Context.IsPlayerFree} menu={Game1.activeClickableMenu?.GetType().Name ?? "none"}", LogLevel.Info);
                this.PressButton(SButton.F6);
                this.step = 7;
                this.stepAt = DateTime.UtcNow + TimeSpan.FromSeconds(2);
                break;
            case 7:
                this.Monitor.Log($"almanac menu={Game1.activeClickableMenu?.GetType().Name ?? "none"}", LogLevel.Info);
                this.TakeScreenshot("world-almanac");
                this.step = 8;
                this.stepAt = DateTime.UtcNow + TimeSpan.FromSeconds(2);
                break;
            case 8:
                this.CloseMenu();
                this.OpenConfigMenu();
                this.step = 9;
                this.stepAt = DateTime.UtcNow + TimeSpan.FromSeconds(3);
                break;
            case 9:
                this.TakeScreenshot("gmcm-settings");
                this.step = 10;
                this.stepAt = DateTime.UtcNow + TimeSpan.FromSeconds(2);
                break;
            case 10:
                this.CloseMenu();
                this.PrepareMachines();
                this.step = 11;
                this.stepAt = DateTime.UtcNow + TimeSpan.FromSeconds(4);
                break;
            case 11:
                this.ClearHudMessages();
                this.PressButton(SButton.F8);
                this.LogPlayer();
                this.heldButton = SButton.D;
                this.step = 12;
                this.stepAt = DateTime.UtcNow + TimeSpan.FromSeconds(0.8);
                break;
            case 12:
                this.LogPlayer();
                this.TakeScreenshot("facing-lock");
                this.heldButton = SButton.None;
                Game1.player.Halt();
                this.step = 13;
                this.stepAt = DateTime.UtcNow + TimeSpan.FromSeconds(2);
                break;
            case 13:
                this.Monitor.Log("capture complete", LogLevel.Info);
                this.step = 14;
                this.stepAt = DateTime.UtcNow + TimeSpan.FromSeconds(2);
                break;
            case 14:
                Environment.Exit(0);
                break;
        }
    }

    private void RunSmokeStep()
    {
        switch (this.step)
        {
            case 0:
                this.PrepareWorld();
                this.ClearHudMessages();
                Game1.warpFarmer("Forest", 30, 17, 2);
                Game1.player.FacingDirection = 2;
                this.TriggerCommand("reminder_add spring 4 Smoke check reminder");
                this.step = 1;
                this.stepAt = DateTime.UtcNow + TimeSpan.FromSeconds(4);
                break;
            case 1:
                this.Check("reminder pop-up appears", Game1.dialogueUp || Game1.activeClickableMenu is DialogueBox, $"dialogueUp={Game1.dialogueUp} menu={Game1.activeClickableMenu?.GetType().Name ?? "none"}");
                this.DismissDialogue();
                this.TriggerCommand("reminder_menu");
                this.step = 2;
                this.stepAt = DateTime.UtcNow + TimeSpan.FromSeconds(2);
                break;
            case 2:
                this.Check("reminders menu opens", Game1.activeClickableMenu?.GetType().Name == "ReminderMenu", Game1.activeClickableMenu?.GetType().Name ?? "none");
                this.CloseMenu();
                this.Check("almanac recipe is taught", Game1.player.craftingRecipes.ContainsKey("World Almanac"));
                this.PressButton(SButton.F6);
                this.step = 3;
                this.stepAt = DateTime.UtcNow + TimeSpan.FromSeconds(2);
                break;
            case 3:
                this.Check("almanac page opens", Game1.activeClickableMenu is LetterViewerMenu, Game1.activeClickableMenu?.GetType().Name ?? "none");
                this.CloseMenu();
                Game1.player.FacingDirection = 1;
                this.TriggerCommand("lockfacing right");
                this.step = 4;
                this.stepAt = DateTime.UtcNow + TimeSpan.FromSeconds(1);
                break;
            case 4:
                Game1.player.FacingDirection = 0;
                this.Check("locked facing rejects property writes", Game1.player.FacingDirection == 1, $"facing={Game1.player.FacingDirection}");
                Game1.player.faceDirection(3);
                this.Check("locked facing redirects faceDirection", Game1.player.FacingDirection == 1, $"facing={Game1.player.FacingDirection}");
                this.TriggerCommand("lockfacing off");
                this.step = 5;
                this.stepAt = DateTime.UtcNow + TimeSpan.FromSeconds(1);
                break;
            case 5:
                Game1.player.FacingDirection = 3;
                this.Check("facing changes after release", Game1.player.FacingDirection == 3, $"facing={Game1.player.FacingDirection}");
                this.TriggerCommand("reminder_add in 1 Tomorrow check");
                this.TriggerCommand("reminder_list");
                this.TriggerCommand("reminder_remove 1");
                this.TriggerCommand("world_info");
                this.step = 6;
                this.stepAt = DateTime.UtcNow + TimeSpan.FromSeconds(1);
                break;
            case 6:
                if (this.smokeFailed)
                {
                    this.Monitor.Log("smoke failed", LogLevel.Error);
                    Environment.Exit(1);
                }
                this.Monitor.Log("smoke complete", LogLevel.Info);
                this.step = 7;
                this.stepAt = DateTime.UtcNow + TimeSpan.FromSeconds(2);
                break;
            case 7:
                Environment.Exit(0);
                break;
        }
    }

    private void Check(string name, bool condition, string? detail = null)
    {
        if (condition)
        {
            this.Monitor.Log($"smoke check passed: {name}", LogLevel.Info);
            return;
        }
        this.smokeFailed = true;
        this.Monitor.Log($"smoke check failed: {name} ({detail ?? "no detail"})", LogLevel.Error);
    }

    private void PrepareWorld()
    {
        Game1.timeOfDay = 1010;
        Game1.isRaining = false;
        Game1.isSnowing = false;
        Game1.isDebrisWeather = false;
        Game1.isLightning = false;
        Game1.currentSeason = "spring";
        Game1.setGraphicsForSeason();
        Game1.options.showMenuBackground = true;
        Game1.options.showClearBackgrounds = true;
        Game1.options.snappyMenus = false;
        Game1.options.gamepadControls = false;
        Game1.displayHUD = true;
        Game1.netWorldState.Value.ShuffleMineChests = Game1.MineChestType.Remixed;
        Game1.spawnMonstersAtNight = false;
        Game1.UseLegacyRandom = false;
        Game1.player.CurrentToolIndex = 0;
        this.Monitor.Log($"prepared world at time={Game1.timeOfDay} season={Game1.currentSeason}", LogLevel.Info);
    }

    private void PrepareAlmanacScene()
    {
        CloseOverlays();
        Game1.timeOfDay = 1030;
        Game1.warpFarmer("Farm", 36, 16, 2);
        Game1.player.FacingDirection = 2;
        this.Monitor.Log($"prepared almanac scene at {Game1.player.TilePoint.X},{Game1.player.TilePoint.Y}", LogLevel.Info);
    }

    private void PrepareMachines()
    {
        CloseOverlays();
        GameLocation farm = Game1.getFarm();
        farm.objects.Clear();
        farm.terrainFeatures.Clear();
        farm.largeTerrainFeatures.Clear();
        farm.resourceClumps.Clear();

        this.origin = this.FindOpenArea(farm, 18, 10);
        int rowY = this.origin.Y + 2;
        int rowX = this.origin.X + 2;
        int machineStartX = rowX + 3;
        int machineWalkY = rowY + 1;

        string keg = this.FindBigCraftable("Keg") ?? "12";
        string jar = this.FindBigCraftable("Preserves Jar") ?? "246";
        for (int i = 0; i < 11; i++)
        {
            string id = i % 2 == 0 ? keg : jar;
            var tile = new Vector2(rowX + i, rowY);
            farm.objects[tile] = new StardewValley.Object(tile, id);
        }

        Game1.warpFarmer("Farm", machineStartX, machineWalkY, 0);
        Game1.player.FacingDirection = 0;
        this.Monitor.Log($"prepared machine scene at Farm {machineStartX},{machineWalkY} time={Game1.timeOfDay}", LogLevel.Info);
    }

    private Point FindOpenArea(GameLocation location, int width, int height)
    {
        for (int y = 22; y < 42; y++)
        {
            for (int x = 25; x < 60; x++)
            {
                bool open = true;
                for (int dy = 0; dy < height && open; dy++)
                {
                    for (int dx = 0; dx < width; dx++)
                    {
                        int tx = x + dx;
                        int ty = y + dy;
                        var tile = new Vector2(tx, ty);
                        if (
                            !location.isTileOnMap(tile)
                            || !location.isTilePassable(tile)
                            || location.isWaterTile(tx, ty)
                            || location.getBuildingAt(tile) is not null)
                        {
                            open = false;
                            break;
                        }
                    }
                }
                if (open)
                    return new Point(x, y);
            }
        }
        this.Monitor.Log("no open farm area found; falling back to 25,15", LogLevel.Warn);
        return new Point(25, 15);
    }

    private string? FindBigCraftable(string name)
    {
        foreach (var entry in Game1.bigCraftableData)
        {
            if (entry.Value.Name == name)
                return entry.Key;
        }
        this.Monitor.Log($"big craftable {name} not found", LogLevel.Warn);
        return null;
    }

    private void AddUpcomingReminders()
    {
        this.TriggerCommand("reminder_add spring 5 every 7 Feed the chickens and refill the hay");
        this.TriggerCommand("reminder_add spring 7 every 28 Check the cask in the cellar");
        this.TriggerCommand("reminder_add fall 13 Birthday: give Abigail an amethyst");
        this.TriggerCommand("reminder_add fall 16 every 112 Stardew Valley Fair: bring 9 items");
    }

    private void DismissDialogue()
    {
        if (Game1.activeClickableMenu is DialogueBox box)
        {
            MethodInfo? close = box.GetType().GetMethod("closeDialogue", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (close is not null)
                close.Invoke(box, null);
        }
        if (Game1.activeClickableMenu is not null)
            Game1.exitActiveMenu();
        Game1.dialogueUp = false;
        Game1.player?.forceCanMove();
    }

    private void CloseMenu()
    {
        if (Game1.activeClickableMenu is not null)
            Game1.exitActiveMenu();
        Game1.activeClickableMenu = null;
    }

    private static void CloseOverlays()
    {
        if (Game1.activeClickableMenu is not null)
            Game1.exitActiveMenu();
        Game1.dialogueUp = false;
        Game1.currentSpeaker = null;
        Game1.eventUp = false;
        Game1.farmEvent = null;
        Game1.farmEventOverride = null;
        if (Game1.currentLocation?.currentEvent is { } currentEvent)
        {
            currentEvent.cleanup();
            Game1.currentLocation.currentEvent = null;
        }
        Game1.player?.forceCanMove();
    }

    private void ClearHudMessages()
    {
        FieldInfo? field = typeof(Game1).GetField("hudMessages", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
        if (field?.GetValue(null) is System.Collections.IList messages)
            messages.Clear();
    }

    private void OpenConfigMenu()
    {
        IGenericModConfigMenuApi? configMenu = this.Helper.ModRegistry.GetApi<IGenericModConfigMenuApi>("spacechase0.GenericModConfigMenu");
        IManifest? mod = this.Helper.ModRegistry.Get("cjber.StardewQol")?.Manifest;
        if (configMenu is null || mod is null)
        {
            this.Monitor.Log($"cannot open config menu (gmcm={configMenu is not null}, mod={mod is not null})", LogLevel.Error);
            return;
        }
        configMenu.OpenModMenu(mod);
        this.Monitor.Log("opened config menu", LogLevel.Info);
    }

    private void TriggerCommand(string input)
    {
        Assembly smapi = typeof(IModHelper).Assembly;
        Type? coreType = smapi.GetType("StardewModdingAPI.Framework.SCore");
        object? core = coreType?.GetProperty("Instance", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public)?.GetValue(null);
        object? queue = coreType?.GetField("RawCommandQueue", BindingFlags.Instance | BindingFlags.NonPublic)?.GetValue(core);
        MethodInfo? add = queue?.GetType().GetMethod("Add", BindingFlags.Instance | BindingFlags.Public);
        if (add is null)
        {
            this.Monitor.Log($"could not queue console command: {input}", LogLevel.Error);
            return;
        }
        add.Invoke(queue, new object[] { input });
        this.Monitor.Log($"queued console command: {input}", LogLevel.Info);
    }

    private void EnsureInputOverride()
    {
        if (this.overrideButton is not null)
            return;
        this.overrideButton = typeof(SButton).Assembly
            .GetType("StardewModdingAPI.Framework.Input.SInputState", throwOnError: false)?
            .GetMethod("OverrideButton", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        if (this.overrideButton is null)
            this.Monitor.Log("cannot find SMAPI input override method", LogLevel.Error);
    }

    private void SetButton(SButton button, bool down)
    {
        this.EnsureInputOverride();
        this.overrideButton?.Invoke(Game1.input, new object[] { button, down });
    }

    private void PressButton(SButton button) => this.SetButton(button, true);

    private void ApplyHeldInput()
    {
        if (this.heldButton != SButton.None && this.saveLoaded)
            this.SetButton(this.heldButton, true);
    }

    private void LogPlayer()
    {
        this.Monitor.Log(
            $"player tile={Game1.player.TilePoint.X},{Game1.player.TilePoint.Y} facing={Game1.player.FacingDirection} frame={Game1.player.FarmerSprite.CurrentFrame}",
            LogLevel.Info);
    }

    private void TakeScreenshot(string name)
    {
        try
        {
            string dir = !string.IsNullOrEmpty(this.outputDir) ? this.outputDir : Path.Combine(Environment.CurrentDirectory, "docs", "screenshots");
            Directory.CreateDirectory(dir);
            string path = Path.Combine(dir, name + ".png");
            using var process = Process.Start(new ProcessStartInfo
            {
                FileName = "import",
                ArgumentList = { "-window", "root", path },
                UseShellExecute = false,
                RedirectStandardError = true,
                RedirectStandardOutput = true
            });
            if (process is null)
            {
                this.Monitor.Log("failed to start import", LogLevel.Error);
                return;
            }
            process.WaitForExit(10000);
            if (process.ExitCode == 0)
                this.Monitor.Log($"saved screenshot {path} activeMenu={Game1.activeClickableMenu?.GetType().Name ?? "none"}", LogLevel.Info);
            else
                this.Monitor.Log($"import failed: {process.StandardError.ReadToEnd()}", LogLevel.Error);
        }
        catch (Exception ex)
        {
            this.Monitor.Log($"screenshot {name} failed: {ex}", LogLevel.Error);
        }
    }
}
