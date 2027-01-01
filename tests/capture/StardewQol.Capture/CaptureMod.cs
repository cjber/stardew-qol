using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewQol.CaptureShared;
using StardewValley;
using StardewValley.Menus;
using StardewValley.Objects;
using StardewValley.TerrainFeatures;

namespace StardewQol.Capture;

/// <summary>Test-only SMAPI mod that creates a fresh new game, stages real game scenes, runs smoke checks and takes screenshots on Xvfb.</summary>
public sealed class CaptureMod : Mod
{
    private readonly string? outputDir = Environment.GetEnvironmentVariable("SQ_CAPTURE_OUT");
    private readonly string mode = Environment.GetEnvironmentVariable("SQ_MODE") ?? "capture";

    private bool worldRequested;
    private bool saveLoaded;
    private int step;
    private DateTime stepAt;
    private Point origin;
    private MethodInfo? overrideButton;
    private SButton heldButton = SButton.None;
    private bool smokeFailed;
    private bool scannerShot;
    private DateTime? scannerSeenAt;
    private readonly DateTime startedAt = DateTime.UtcNow;

    public override void Entry(IModHelper helper)
    {
        helper.Events.GameLoop.GameLaunched += (_, _) => this.Monitor.Log($"harness started mode={this.mode}", LogLevel.Info);
        helper.Events.GameLoop.UpdateTicked += (_, _) => this.OnUpdateTicked();
        helper.Events.GameLoop.UpdateTicked += (_, _) => this.ApplyHeldInput();
    }

    private void OnUpdateTicked()
    {
        // The game's own pointer would sit in every shot; the real one is parked off the scene by the capture script.
        if (Game1.options is not null)
            Game1.options.hardwareCursor = true;

        if (!this.worldRequested && Game1.activeClickableMenu is TitleMenu)
        {
            if (this.mode != "smoke" && !this.scannerShot)
            {
                this.CaptureScanner();
                return;
            }
            if (this.mode == "scanner")
                return;

            this.worldRequested = NewWorld.TryCreate(coop: false);
            this.Monitor.Log("creating a new game", LogLevel.Info);
            return;
        }

        if (!this.saveLoaded && Context.IsWorldReady && Game1.activeClickableMenu is null)
        {
            this.saveLoaded = true;
            CaptureDisplay.Fill();
            this.step = 0;
            this.stepAt = DateTime.UtcNow + TimeSpan.FromSeconds(5);
            this.Monitor.Log($"world ready; location={Game1.currentLocation?.NameOrUniqueName} tile={Game1.player.TilePoint.X},{Game1.player.TilePoint.Y} date={Game1.currentSeason} {Game1.dayOfMonth}", LogLevel.Info);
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

    /// <summary>Waits for the obsolete mod scanner that opens over the title screen, photographs it, then dismisses it.</summary>
    private void CaptureScanner()
    {
        if (TitleMenu.subMenu?.GetType().Name != "ScannerMenu")
        {
            if (DateTime.UtcNow - this.startedAt > TimeSpan.FromSeconds(60))
            {
                this.Monitor.Log("the obsolete mod scanner never opened over the title screen", LogLevel.Error);
                Environment.Exit(1);
            }
            return;
        }

        if (this.scannerSeenAt is null)
        {
            // The intro logos hide the title menu and its scanner window until they finish.
            this.scannerSeenAt = DateTime.UtcNow;
            CaptureDisplay.Fill();
            (Game1.activeClickableMenu as TitleMenu)?.skipToTitleButtons();
        }
        if (DateTime.UtcNow - this.scannerSeenAt < TimeSpan.FromSeconds(5))
            return;

        this.TakeScreenshot("obsolete-scanner");
        this.scannerShot = true;
        if (this.mode == "scanner")
        {
            this.Monitor.Log("capture complete", LogLevel.Info);
            return;
        }
        TitleMenu.subMenu = null;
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
                this.PrepareCropField();
                this.step = 6;
                this.stepAt = DateTime.UtcNow + TimeSpan.FromSeconds(4);
                break;
            case 6:
                this.ClearHudMessages();
                Game1.displayHUD = false;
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
                Game1.displayHUD = true;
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
                this.step = 11;
                this.stepAt = DateTime.UtcNow + TimeSpan.FromSeconds(1);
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
                this.heldButton = SButton.None;
                Game1.player.Halt();
                this.WaterRowsBehind();
                this.ClearHudMessages();
                this.step = 13;
                this.stepAt = DateTime.UtcNow + TimeSpan.FromSeconds(0.5);
                break;
            case 13:
                // The screenshot is the last drawn frame, so it is taken a beat after the toast is cleared.
                this.TakeScreenshot("facing-lock");
                this.step = 14;
                this.stepAt = DateTime.UtcNow + TimeSpan.FromSeconds(1);
                break;
            case 14:
                this.heldButton = SButton.None;
                this.TriggerCommand("lockfacing off");
                this.PrepareBriefingScene();
                this.step = 15;
                this.stepAt = DateTime.UtcNow + TimeSpan.FromSeconds(3);
                break;
            case 15:
                this.ClearHudMessages();
                Game1.netWorldState.Value.GetWeatherForLocation("Default").WeatherForTomorrow = "Rain";
                this.Monitor.Log($"briefing weather today={Game1.netWorldState.Value.GetWeatherForLocation("Default").Weather} tomorrow={Game1.netWorldState.Value.GetWeatherForLocation("Default").WeatherForTomorrow}", LogLevel.Info);
                this.PressButton(SButton.F5);
                this.step = 16;
                this.stepAt = DateTime.UtcNow + TimeSpan.FromSeconds(2);
                break;
            case 16:
                this.Monitor.Log($"briefing menu={Game1.activeClickableMenu?.GetType().Name ?? "none"}", LogLevel.Info);
                this.TakeScreenshot("farm-briefing");
                this.Monitor.Log("capture complete", LogLevel.Info);
                this.step = 17;
                this.stepAt = DateTime.UtcNow + TimeSpan.FromSeconds(2);
                break;
            case 17:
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
                this.Check("wild spring onion is ripe", this.GrowWildForage().readyForHarvest());
                this.TriggerCommand("briefing");
                this.step = 6;
                this.stepAt = DateTime.UtcNow + TimeSpan.FromSeconds(2);
                break;
            case 6:
                this.Check("farm briefing opens", Game1.activeClickableMenu?.GetType().Name == "BriefingMenu", Game1.activeClickableMenu?.GetType().Name ?? "none");
                int ripe = this.BriefingFact("CropsRipe");
                int withering = this.BriefingFact("CropsWithering");
                int thirsty = this.BriefingFact("CropsToWater");
                this.Check("briefing ignores forage crops", ripe == 0 && withering == 0 && thirsty == 0, $"ripe={ripe} withering={withering} thirsty={thirsty}");
                this.CloseMenu();
                this.PlantBriefingCrops();
                this.TriggerCommand("briefing");
                this.step = 7;
                this.stepAt = DateTime.UtcNow + TimeSpan.FromSeconds(2);
                break;
            case 7:
                this.Check("farm briefing reopens after planting", Game1.activeClickableMenu?.GetType().Name == "BriefingMenu", Game1.activeClickableMenu?.GetType().Name ?? "none");
                int planted = this.BriefingFact("CropsRipe");
                this.Check("briefing counts farm, pot and greenhouse crops", planted == 3, $"ripe={planted}");
                int growing = this.BriefingFact("CropsToWater");
                this.Check("briefing counts planted wild seeds", growing == 1, $"thirsty={growing}");
                this.CloseMenu();
                this.step = 8;
                this.stepAt = DateTime.UtcNow + TimeSpan.FromSeconds(1);
                break;
            case 8:
                if (this.smokeFailed)
                {
                    this.Monitor.Log("smoke failed", LogLevel.Error);
                    Environment.Exit(1);
                }
                this.Monitor.Log("smoke complete", LogLevel.Info);
                this.step = 9;
                this.stepAt = DateTime.UtcNow + TimeSpan.FromSeconds(2);
                break;
            case 9:
                Environment.Exit(0);
                break;
        }
    }

    /// <summary>
    /// Grows a ripe spring onion and a dry ginger root as Stardew spawns them, since a new world may have none.
    /// Returns the onion's soil.
    /// </summary>
    private HoeDirt GrowWildForage()
    {
        GameLocation forest = Game1.getLocationFromName("Forest");
        Vector2 tile = this.FindOpenArea(forest, 2, 1).ToVector2();
        Vector2 next = tile + new Vector2(1, 0);
        var onion = new HoeDirt(0, new Crop(true, Crop.forageCrop_springOnionID, (int)tile.X, (int)tile.Y, forest));
        forest.terrainFeatures[tile] = onion;
        forest.terrainFeatures[next] = new HoeDirt(0, new Crop(true, Crop.forageCrop_gingerID, (int)next.X, (int)next.Y, forest));
        return onion;
    }

    /// <summary>Plants a ripe parsnip in farm soil, a garden pot and the greenhouse, and dry wild seeds on the farm.</summary>
    private void PlantBriefingCrops()
    {
        GameLocation farm = Game1.getFarm();
        GameLocation greenhouse = Game1.getLocationFromName("Greenhouse");
        Vector2 soil = this.FindOpenArea(farm, 3, 1).ToVector2();
        farm.terrainFeatures[soil] = new HoeDirt(0, RipeParsnip(farm, soil));

        Vector2 potTile = soil + new Vector2(1, 0);
        var pot = new IndoorPot(potTile);
        pot.hoeDirt.Value.crop = RipeParsnip(farm, potTile);
        farm.objects[potTile] = pot;

        Vector2 wild = soil + new Vector2(2, 0);
        farm.terrainFeatures[wild] = new HoeDirt(0, new Crop("495", (int)wild.X, (int)wild.Y, farm));

        var bed = new Vector2(8, 12);
        greenhouse.terrainFeatures[bed] = new HoeDirt(0, RipeParsnip(greenhouse, bed));
    }

    private static Crop RipeParsnip(GameLocation location, Vector2 tile)
    {
        var crop = new Crop("472", (int)tile.X, (int)tile.Y, location);
        crop.growCompletely();
        return crop;
    }

    private int BriefingFact(string property)
    {
        FieldInfo? field = Game1.activeClickableMenu?.GetType().GetField("facts", BindingFlags.Instance | BindingFlags.NonPublic);
        object? facts = field?.GetValue(Game1.activeClickableMenu);
        PropertyInfo? prop = facts?.GetType().GetProperty(property, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        return prop?.GetValue(facts) is int value ? value : -1;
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
        Game1.dayOfMonth = 4;
        Game1.year = 1;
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

    /// <summary>Plants a lived-in crop field on the farm and stands the player at the start of its middle aisle.</summary>
    private void PrepareCropField()
    {
        CloseOverlays();
        Game1.timeOfDay = 1030;
        GameLocation farm = Game1.getFarm();

        this.origin = this.FindOpenArea(farm, 20, 11);
        for (int dy = -1; dy <= 11; dy++)
        {
            for (int dx = -1; dx <= 20; dx++)
            {
                var tile = new Vector2(this.origin.X + dx, this.origin.Y + dy);
                farm.objects.Remove(tile);
                farm.terrainFeatures.Remove(tile);
            }
        }

        string[] seeds = { "472", "475", "474", "477", "473", "472" };
        int[] rows = { 1, 2, 3, 6, 7, 8 };
        for (int r = 0; r < rows.Length; r++)
        {
            for (int x = 1; x < 19; x++)
            {
                string seed = seeds[(r / 3 * 3 + (x / 4)) % seeds.Length];
                int tx = this.origin.X + x;
                int ty = this.origin.Y + rows[r];
                var crop = new Crop(seed, tx, ty, farm);
                crop.growCompletely();
                farm.terrainFeatures[new Vector2(tx, ty)] = new HoeDirt(0, crop);
            }
        }

        // Scarecrow in the aisle's end, a few trees and tufts of grass around the edges.
        farm.objects[new Vector2(this.origin.X + 19, this.origin.Y + 4)] = new StardewValley.Object(new Vector2(this.origin.X + 19, this.origin.Y + 4), "8");
        foreach (int dx in new[] { -1, 20 })
        {
            foreach (int dy in new[] { 0, 5, 10 })
                farm.terrainFeatures.TryAdd(new Vector2(this.origin.X + dx, this.origin.Y + dy), new Tree("1", 5));
        }
        for (int x = 0; x < 20; x += 3)
        {
            farm.terrainFeatures.TryAdd(new Vector2(this.origin.X + x, this.origin.Y + 10), new Grass(1, 4));
            farm.terrainFeatures.TryAdd(new Vector2(this.origin.X + x + 1, this.origin.Y), new Grass(1, 4));
        }

        int startX = this.origin.X + 3;
        int aisleY = this.origin.Y + 4;
        // The watering can, so the shot shows the tool the facing lock keeps aimed at the row above.
        Game1.player.CurrentToolIndex = 2;
        Game1.warpFarmer("Farm", startX, aisleY, 0);
        Game1.player.FacingDirection = 0;
        this.Monitor.Log($"prepared crop field at Farm {startX},{aisleY} time={Game1.timeOfDay}", LogLevel.Info);
    }

    /// <summary>Stages a late-fall morning on the planted field: a few ripe crops, pumpkins that cannot finish before winter, dry soil, finished machines, rain tomorrow and a birthday today.</summary>
    private void PrepareBriefingScene()
    {
        CloseOverlays();
        Game1.displayHUD = true;
        GameLocation farm = Game1.getFarm();

        // Pick the late-fall day where the most villagers have a birthday this week, so the page is full.
        var people = Utility.getAllCharacters().Where(n => n.CanSocialize && !string.IsNullOrEmpty(n.Birthday_Season)).ToList();
        int bestDay = 22, bestCount = -1;
        for (int day = 22; day <= 27; day++)
        {
            int count = people.Count(n => n.Birthday_Season == "fall" && n.Birthday_Day >= day && n.Birthday_Day <= day + 7);
            if (count > bestCount) { bestCount = count; bestDay = day; }
        }
        Game1.currentSeason = "fall";
        Game1.dayOfMonth = bestDay;
        Game1.year = 1;
        Game1.setGraphicsForSeason();
        Game1.timeOfDay = 710;
        foreach (NPC npc in people)
            Game1.player.friendshipData.TryAdd(npc.Name, new Friendship(250));
        this.Monitor.Log($"briefing day=fall {bestDay} birthdays={bestCount}", LogLevel.Info);

        Game1.netWorldState.Value.GetWeatherForLocation("Default").WeatherForTomorrow = "Rain";

        // Half the rows are ready, half are pumpkins in the ground too young to finish before winter; the soil is dry.
        foreach (var (pos, feature) in farm.terrainFeatures.Pairs.ToList())
        {
            if (feature is not HoeDirt { crop: { } crop } dirt)
                continue;
            dirt.state.Value = 0;
            int row = (int)pos.Y - this.origin.Y;
            if (row >= 6)
            {
                dirt.crop = new Crop("490", (int)pos.X, (int)pos.Y, farm);
                dirt.crop.currentPhase.Value = 1;
            }
        }
        this.PlaceReadyMachines(farm);

        this.TriggerCommand("reminder_add fall 27 Spirit's Eve costume");
        this.TriggerCommand("reminder_add in 3 Sell the pumpkins");
        this.TriggerCommand("reminder_add winter 1 Buy winter seeds");
        Game1.player.CurrentToolIndex = 0;
        Game1.warpFarmer("Farm", this.origin.X + 3, this.origin.Y + 4, 0);
        Game1.player.FacingDirection = 0;
    }

    private void PlaceReadyMachines(GameLocation farm)
    {
        for (int i = 0; i < 3; i++)
        {
            var tile = new Vector2(this.origin.X + 22 + i, this.origin.Y + 2);
            farm.objects.Remove(tile);
            var keg = new StardewValley.Object(tile, "12");
            keg.heldObject.Value = ItemRegistry.Create<StardewValley.Object>("(O)348");
            keg.readyForHarvest.Value = true;
            keg.MinutesUntilReady = 0;
            farm.objects[tile] = keg;
        }
    }

    /// <summary>Waters the row above the aisle up to the player, as if they had been walking it.</summary>
    private void WaterRowsBehind()
    {
        GameLocation farm = Game1.getFarm();
        int playerX = Game1.player.TilePoint.X;
        for (int x = this.origin.X + 1; x <= playerX; x++)
        {
            foreach (int row in new[] { 1, 2, 3 })
            {
                if (farm.terrainFeatures.TryGetValue(new Vector2(x, this.origin.Y + row), out TerrainFeature feature) && feature is HoeDirt dirt)
                    dirt.state.Value = 1;
            }
        }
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

    private void AddUpcomingReminders()
    {
        this.TriggerCommand("reminder_add spring 5 every 7 Feed the chickens");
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
            CaptureDisplay.ValidateScreenshot();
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
