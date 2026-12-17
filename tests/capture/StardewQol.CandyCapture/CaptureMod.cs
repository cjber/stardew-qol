using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.Menus;

namespace StardewQol.CandyCapture;

/// <summary>Test-only SMAPI mod that loads a fixed save, plays the Candy Hunt and takes screenshots on Xvfb.</summary>
public sealed class CaptureMod : Mod
{
    private const string CandyMarker = "cjber.StardewQol/CandyHunt/candy";
    private const string FinaleMarker = "cjber.StardewQol/CandyHunt/finale";
    private const string PlayedDateKey = "cjber.StardewQol/CandyHunt/playedDate";
    private const int Goal = 6;

    private readonly string? saveSlot = Environment.GetEnvironmentVariable("SQ_CAPTURE_SAVE");
    private readonly string? outputDir = Environment.GetEnvironmentVariable("SQ_CAPTURE_OUT");

    private DateTime titleSeenAt;
    private bool loadRequested;
    private bool saveLoaded;
    private bool windowPositioned;
    private bool commandQueued;
    private int step;
    private DateTime stepAt;
    private int warpX = 32;
    private int warpY = 64;
    private int startMoney;
    private readonly List<Vector2> sweetTiles = new();
    private Vector2 currentSweet;
    private int collectedSweet;
    private string? requestNpcName;
    private string? requestItemId;
    private NPC? requestNpc;

    public override void Entry(IModHelper helper)
    {
        if (int.TryParse(Environment.GetEnvironmentVariable("SQ_CAPTURE_X"), out int x))
            this.warpX = x;
        if (int.TryParse(Environment.GetEnvironmentVariable("SQ_CAPTURE_Y"), out int y))
            this.warpY = y;

        helper.Events.GameLoop.SaveLoaded += (_, _) =>
        {
            this.saveLoaded = true;
            this.step = 0;
            this.stepAt = DateTime.UtcNow + TimeSpan.FromSeconds(4);
            this.Monitor.Log(
                $"save loaded; location={Game1.currentLocation?.NameOrUniqueName} tile={Game1.player.TilePoint.X},{Game1.player.TilePoint.Y} date={Game1.currentSeason} {Game1.dayOfMonth} time={Game1.timeOfDay}",
                LogLevel.Info);
        };
        helper.Events.GameLoop.UpdateTicked += (_, _) => this.OnUpdateTicked();
    }

    private void OnUpdateTicked()
    {
        if (!this.loadRequested && Game1.activeClickableMenu is TitleMenu && this.saveSlot is not null)
        {
            if (this.titleSeenAt == default)
                this.titleSeenAt = DateTime.UtcNow;
            if (DateTime.UtcNow - this.titleSeenAt < TimeSpan.FromSeconds(2))
                return;
            this.loadRequested = true;
            this.Monitor.Log($"loading save {this.saveSlot}", LogLevel.Info);
            Game1.exitActiveMenu();
            SaveGame.Load(this.saveSlot);
            return;
        }

        if (!this.windowPositioned && Game1.game1 is not null)
        {
            Game1.options.hardwareCursor = true;
            this.PositionWindow();
        }

        if (!this.saveLoaded || !Context.IsWorldReady || Game1.player is null)
            return;

        if (DateTime.UtcNow < this.stepAt)
            return;

        try
        {
            this.RunStep();
        }
        catch (Exception ex)
        {
            this.Monitor.Log($"capture step {this.step} failed: {ex}", LogLevel.Error);
            Environment.Exit(1);
        }
    }

    private void RunStep()
    {
        switch (this.step)
        {
            case 0:
                this.PrepareWorld();
                this.step = 14;
                this.stepAt = DateTime.UtcNow + TimeSpan.FromSeconds(0.5);
                break;
            case 14:
                this.StageTownBeforeHunt();
                break;
            case 1:
                this.WaitForHunt();
                break;
            case 2:
                this.TakeScreenshot("candy-hunt-hud");
                this.PrepareRequestShot();
                this.step = 3;
                this.stepAt = DateTime.UtcNow + TimeSpan.FromSeconds(3.0);
                break;
            case 3:
                this.TakeScreenshot("candy-villager-wish");
                CloseOverlays();
                this.DeliverRequest();
                this.step = 4;
                this.stepAt = DateTime.UtcNow + TimeSpan.FromSeconds(1.0);
                break;
            case 4:
                CloseOverlays();
                this.LogRequests("after delivery");
                this.PrepareSweetCollection();
                this.MoveToNextSweet();
                this.step = 6;
                this.stepAt = DateTime.UtcNow + TimeSpan.FromSeconds(0.7);
                break;
            case 6:
                this.MoveToNextSweet();
                this.step = 7;
                this.stepAt = DateTime.UtcNow + TimeSpan.FromSeconds(0.7);
                break;
            case 7:
                this.CheckSweetPickup();
                break;
            case 8:
                this.PrepareFinaleShot();
                this.step = 9;
                this.stepAt = DateTime.UtcNow + TimeSpan.FromSeconds(1.2);
                break;
            case 9:
                this.TakeScreenshot("candy-finale");
                this.CollectFinale();
                this.step = 10;
                this.stepAt = DateTime.UtcNow + TimeSpan.FromSeconds(1.5);
                break;
            case 10:
                CloseOverlays();
                this.LogWinState();
                Game1.options.desiredBaseZoomLevel = 1f;
                PlacePlayer(this.warpX, this.warpY, 2);
                this.step = 11;
                this.stepAt = DateTime.UtcNow + TimeSpan.FromSeconds(0.8);
                break;
            case 11:
                this.TakeScreenshot("candy-win");
                this.Monitor.Log("capture complete", LogLevel.Info);
                this.step = 13;
                this.stepAt = DateTime.UtcNow + TimeSpan.FromSeconds(1);
                break;
            case 13:
                Environment.Exit(0);
                break;
        }
    }

    private void PrepareWorld()
    {
        Game1.timeOfDay = 1000;
        Game1.isRaining = false;
        Game1.isSnowing = false;
        Game1.isDebrisWeather = false;
        Game1.isLightning = false;
        Game1.currentSeason = "fall";
        Game1.dayOfMonth = 27;
        Game1.year = 1;
        Game1.setGraphicsForSeason();
        Game1.player.modData[PlayedDateKey] = $"{Game1.currentSeason.ToLowerInvariant()} {Game1.dayOfMonth} {Game1.year}";
        for (int i = 0; i < Game1.player.Items.Count; i++)
            Game1.player.Items[i] = null;
        Game1.player.changeHairColor(new Color(92, 48, 30));
        Game1.player.changePantsColor(new Color(58, 40, 74));
        Game1.options.desiredBaseZoomLevel = 1f;
        CloseOverlays();
        Game1.warpFarmer("Town", this.warpX, this.warpY, 2);
        this.Monitor.Log($"warp requested to Town {this.warpX},{this.warpY}; time={Game1.timeOfDay} season={Game1.currentSeason} day={Game1.dayOfMonth}", LogLevel.Info);
    }

    private void StageTownBeforeHunt()
    {
        if (Game1.currentLocation is not { } town || !string.Equals(town.Name, "Town", StringComparison.OrdinalIgnoreCase))
        {
            this.stepAt = DateTime.UtcNow + TimeSpan.FromSeconds(0.3);
            return;
        }
        this.AddVillagers(town);
        this.PlacePumpkins(town);
        Game1.player.modData.Remove(PlayedDateKey);
        this.Monitor.Log(
            $"staged Town with {town.characters.Count} villagers; map={town.map.Layers[0].LayerWidth}x{town.map.Layers[0].LayerHeight}",
            LogLevel.Info);
        this.step = 1;
        this.stepAt = DateTime.UtcNow + TimeSpan.FromSeconds(0.5);
    }

    private void AddVillagers(GameLocation? town)
    {
        if (town is null)
            return;
        (string Name, int X, int Y, int Facing)[] villagers =
        {
            ("Lewis", this.warpX - 3, this.warpY - 2, 2),
            ("Pam", this.warpX + 3, this.warpY - 2, 2),
            ("Pierre", this.warpX, this.warpY - 4, 2),
        };
        foreach ((string name, int x, int y, int facing) in villagers)
        {
            if (town.characters.Any(c => c.Name == name))
                continue;
            Texture2D portrait = this.Helper.GameContent.Load<Texture2D>("Portraits/" + name);
            AnimatedSprite sprite = new("Characters/" + name, 0, 16, 32);
            Vector2 position = new(x * 64, y * 64);
            NPC npc = new(sprite, position, "Town", facing, name, false, portrait);
            npc.DefaultMap = "Town";
            npc.DefaultPosition = position;
            npc.DefaultFacingDirection = facing;
            npc.Breather = false;
            npc.displayName = name;
            town.addCharacter(npc);
            if (!Game1.player.friendshipData.ContainsKey(name))
                Game1.player.friendshipData[name] = new Friendship();
        }
    }

    private void PlacePumpkins(GameLocation? town)
    {
        if (town is null)
            return;
        (int X, int Y)[] pumpkins =
        {
            (this.warpX - 5, this.warpY - 2),
            (this.warpX + 5, this.warpY - 2),
            (this.warpX - 4, this.warpY + 4),
            (this.warpX + 4, this.warpY + 4),
        };
        foreach ((int x, int y) in pumpkins)
        {
            Vector2 tile = new(x, y);
            if (!town.isTileOnMap(tile) || town.objects.ContainsKey(tile) || town.terrainFeatures.ContainsKey(tile))
                continue;
            if (Game1.player.TilePoint.X == x && Game1.player.TilePoint.Y == y)
                continue;
            if (town.characters.Any(c => c.TilePoint.X == x && c.TilePoint.Y == y))
                continue;
            if (ItemRegistry.Create("(O)276", 1, 0, allowNull: true) is StardewValley.Object pumpkin)
            {
                pumpkin.TileLocation = tile;
                town.objects.Add(tile, pumpkin);
            }
        }
    }

    private void WaitForHunt()
    {
        List<(Vector2 Tile, string Id)> candies = this.FindCandies();
        if (candies.Count == 0)
        {
            if (!this.commandQueued)
            {
                this.commandQueued = true;
                this.Monitor.Log("no candies spawned on warp; queuing trick_or_treat_start", LogLevel.Info);
                this.TriggerConsoleCommand("trick_or_treat_start");
            }
            this.stepAt = DateTime.UtcNow + TimeSpan.FromSeconds(1);
            return;
        }

        this.Monitor.Log(
            $"hunt active with {candies.Count} candies: {string.Join(", ", candies.Select(c => $"{c.Id}@({c.Tile.X},{c.Tile.Y})"))}",
            LogLevel.Info);
        this.LogRequests("at hunt start");
        this.StageTown();
        this.LogTownCharacters();
        ClearHudMessages();
        Game1.options.desiredBaseZoomLevel = 1f;
        PlacePlayer(this.warpX, this.warpY, 2);
        this.step = 2;
        this.stepAt = DateTime.UtcNow + TimeSpan.FromSeconds(2.2);
    }

    private void StageTown()
    {
        if (Game1.currentLocation is not { } town)
            return;
        foreach (NPC npc in town.characters)
        {
            if (!npc.IsVillager)
                continue;
            StageNpc(npc, npc.TilePoint.X, npc.TilePoint.Y, 2);
        }
    }

    private void LogTownCharacters()
    {
        if (Game1.currentLocation is not { } town)
            return;
        string names = string.Join(", ", town.characters.Select(c => $"{c.Name}{(c.IsVillager ? "" : "*")}@({c.TilePoint.X},{c.TilePoint.Y})"));
        this.Monitor.Log($"town characters: {names}", LogLevel.Info);
    }

    // Reads the live wish list from the bundle's candy hunt session.
    private List<(string? NpcName, string? ItemId)> ReadRequests()
    {
        const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        List<(string?, string?)> result = new();
        IModInfo? info = this.Helper.ModRegistry.Get("cjber.StardewQol");
        object? bundle = info?.GetType().GetProperty("Mod", Any)?.GetValue(info);
        object? feature = bundle?.GetType().GetProperty("CandyHunt", Any)?.GetValue(bundle);
        object? session = feature?.GetType().GetField("_session", Any)?.GetValue(feature);
        if (session?.GetType().GetProperty("Requests", Any)?.GetValue(session) is not IEnumerable requests)
            return result;
        foreach (object request in requests)
        {
            Type type = request.GetType();
            result.Add((type.GetProperty("NpcName")?.GetValue(request) as string, type.GetProperty("ItemId")?.GetValue(request) as string));
        }
        return result;
    }

    private void LogRequests(string label)
    {
        List<(string? NpcName, string? ItemId)> requests = ReadRequests();
        this.Monitor.Log($"requests {label}: {string.Join(", ", requests.Select(r => $"{r.NpcName}={r.ItemId}"))}", LogLevel.Info);
    }

    private void PrepareRequestShot()
    {
        if (Game1.currentLocation is not { } town)
            return;
        List<(string? NpcName, string? ItemId)> requests = ReadRequests();
        (string? npcName, string? itemId) = requests.FirstOrDefault(r => r.NpcName is not null);
        if (npcName is null || itemId is null)
        {
            this.Monitor.Log("no villager request was created, cannot capture the request dialogue", LogLevel.Error);
            Environment.Exit(1);
            return;
        }
        this.requestNpcName = npcName;
        this.requestItemId = itemId;
        this.requestNpc = town.characters.FirstOrDefault(c => c.Name == npcName);
        if (this.requestNpc is null)
        {
            this.Monitor.Log($"requesting villager {npcName} is not in Town", LogLevel.Error);
            Environment.Exit(1);
            return;
        }
        StageNpc(this.requestNpc, this.warpX, this.warpY - 3, 2);
        int otherX = this.warpX - 7;
        foreach (NPC other in town.characters)
        {
            if (ReferenceEquals(other, this.requestNpc) || !other.IsVillager)
                continue;
            StageNpc(other, otherX, this.warpY - 4, 2);
            otherX += 14;
        }
        Game1.options.desiredBaseZoomLevel = 1.25f;
        PlacePlayer(this.warpX, this.warpY - 1, 0);
        ClearHudMessages();
        CloseOverlays();
        this.requestNpc.checkAction(Game1.player, Game1.currentLocation);
        this.Monitor.Log($"opened request dialogue for {npcName} asking for {itemId}; activeMenu={Game1.activeClickableMenu?.GetType().Name ?? "none"}", LogLevel.Info);
    }

    private void DeliverRequest()
    {
        if (this.requestNpc is null || this.requestItemId is null)
            return;
        Item? item = ItemRegistry.Create(this.requestItemId, 1, 0, allowNull: true);
        if (item is null)
            return;
        Game1.player.addItemToInventoryBool(item);
        this.requestNpc.checkAction(Game1.player, Game1.currentLocation);
        this.Monitor.Log($"delivered {this.requestItemId} to {this.requestNpcName}; activeMenu={Game1.activeClickableMenu?.GetType().Name ?? "none"}", LogLevel.Info);
    }

    private void PrepareSweetCollection()
    {
        this.sweetTiles.Clear();
        this.sweetTiles.AddRange(this.FindCandies()
            .Where(c => c.Id != "(O)cjber.TrickOrTreatCandyHunt_CursedCandy")
            .Select(c => c.Tile));
        this.collectedSweet = 0;
        this.startMoney = Game1.player.Money;
        this.Monitor.Log($"sweet candies available: {this.sweetTiles.Count}", LogLevel.Info);
        if (this.sweetTiles.Count < Goal)
        {
            this.Monitor.Log("not enough sweet candies to reach the goal", LogLevel.Error);
            Environment.Exit(1);
        }
    }

    private void MoveToNextSweet()
    {
        if (this.collectedSweet >= Goal || this.collectedSweet >= this.sweetTiles.Count)
        {
            this.Monitor.Log("ran out of sweet candies before reaching the goal", LogLevel.Error);
            Environment.Exit(1);
            return;
        }
        if (this.collectedSweet == Goal - 1)
            ClearHudMessages();
        this.currentSweet = this.sweetTiles[this.collectedSweet];
        Game1.options.desiredBaseZoomLevel = 1f;
        PlacePlayer((int)this.currentSweet.X, (int)this.currentSweet.Y, 0);
        this.Monitor.Log($"moving to sweet candy {this.collectedSweet} at ({this.currentSweet.X},{this.currentSweet.Y})", LogLevel.Info);
    }

    private void CheckSweetPickup()
    {
        bool stillThere = this.FindCandies().Any(c => c.Tile == this.currentSweet);
        if (stillThere)
        {
            this.Monitor.Log($"sweet candy at ({this.currentSweet.X},{this.currentSweet.Y}) still present; retrying", LogLevel.Warn);
            this.step = 6;
            this.stepAt = DateTime.UtcNow + TimeSpan.FromSeconds(0.5);
            return;
        }
        this.collectedSweet++;
        this.Monitor.Log($"collected sweet candy {this.collectedSweet}/{Goal}; money={Game1.player.Money}", LogLevel.Info);
        if (this.collectedSweet >= Goal)
        {
            this.step = 8;
            this.stepAt = DateTime.UtcNow + TimeSpan.FromSeconds(3.5);
            return;
        }
        this.step = 6;
        this.stepAt = DateTime.UtcNow + TimeSpan.FromSeconds(0.5);
    }

    private void PrepareFinaleShot()
    {
        Vector2? finale = this.FindFinaleTile();
        if (!finale.HasValue)
        {
            this.Monitor.Log("the finale Great Pumpkin was not spawned", LogLevel.Error);
            Environment.Exit(1);
            return;
        }
        this.Monitor.Log($"framing finale Great Pumpkin at ({finale.Value.X},{finale.Value.Y})", LogLevel.Info);
        GameLocation location = Game1.currentLocation;
        (int X, int Y, int Facing)[] offsets =
        {
            (-2, 0, 1),
            (2, 0, 3),
            (0, 2, 0),
            (0, -2, 2),
            (-2, 1, 1),
            (2, 1, 3),
            (-2, -1, 1),
            (2, -1, 3),
        };
        int standX = (int)finale.Value.X - 2;
        int standY = (int)finale.Value.Y;
        int facing = 1;
        foreach ((int dx, int dy, int face) in offsets)
        {
            int x = (int)finale.Value.X + dx;
            int y = (int)finale.Value.Y + dy;
            Vector2 candidate = new(x, y);
            if (!location.isTileOnMap(candidate) || !location.isTilePassable(candidate) || location.isWaterTile(x, y))
                continue;
            if (location.objects.ContainsKey(candidate))
                continue;
            standX = x;
            standY = y;
            facing = face;
            break;
        }
        Game1.options.desiredBaseZoomLevel = 1.25f;
        PlacePlayer(standX, standY, facing);
        this.Monitor.Log($"standing at ({standX},{standY}) facing {facing} for finale pumpkin at ({finale.Value.X},{finale.Value.Y})", LogLevel.Info);
    }

    private void CollectFinale()
    {
        Vector2? finale = this.FindFinaleTile();
        if (!finale.HasValue)
        {
            this.Monitor.Log("finale pumpkin missing before pickup", LogLevel.Error);
            Environment.Exit(1);
            return;
        }
        ClearHudMessages();
        PlacePlayer((int)finale.Value.X, (int)finale.Value.Y, 0);
    }

    private void LogWinState()
    {
        string items = string.Join(", ", Game1.player.Items.Where(i => i is not null).Select(i => i!.DisplayName));
        this.Monitor.Log($"after finale; money={Game1.player.Money} (start {this.startMoney}); items={items}", LogLevel.Info);
    }

    private Vector2? FindFinaleTile()
    {
        if (Game1.currentLocation is not { } location)
            return null;
        foreach (KeyValuePair<Vector2, StardewValley.Object> pair in location.objects.Pairs)
        {
            if (pair.Value is not null && pair.Value.modData.ContainsKey(FinaleMarker))
                return pair.Key;
        }
        return null;
    }

    private List<(Vector2 Tile, string Id)> FindCandies()
    {
        List<(Vector2 Tile, string Id)> result = new();
        if (Game1.currentLocation is not { } location)
            return result;
        foreach (KeyValuePair<Vector2, StardewValley.Object> pair in location.objects.Pairs)
        {
            if (pair.Value is not null && pair.Value.modData.TryGetValue(CandyMarker, out string? id) && id is not null)
                result.Add((pair.Key, id));
        }
        result.Sort((a, b) => a.Tile.Y != b.Tile.Y ? a.Tile.Y.CompareTo(b.Tile.Y) : a.Tile.X.CompareTo(b.Tile.X));
        return result;
    }

    private static void PlacePlayer(int x, int y, int facing)
    {
        Game1.player.Position = new Vector2(x * 64, y * 64);
        Game1.player.faceDirection(facing);
        Game1.player.FacingDirection = facing;
    }

    private static void StageNpc(NPC npc, int x, int y, int facing)
    {
        npc.controller = null;
        npc.temporaryController = null;
        npc.followSchedule = false;
        npc.movementPause = 99999;
        npc.Breather = false;
        npc.Position = new Vector2(x * 64, y * 64);
        npc.faceDirection(facing);
    }

    private void TriggerConsoleCommand(string input)
    {
        Assembly smapi = typeof(IModHelper).Assembly;
        Type? coreType = smapi.GetType("StardewModdingAPI.Framework.SCore");
        object? core = coreType?.GetProperty("Instance", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public)?.GetValue(null);
        object? queue = coreType?.GetField("RawCommandQueue", BindingFlags.Instance | BindingFlags.NonPublic)?.GetValue(core);
        MethodInfo? add = queue?.GetType().GetMethod("Add", BindingFlags.Instance | BindingFlags.Public);
        if (add is null)
        {
            this.Monitor.Log($"could not queue the {input} console command", LogLevel.Error);
            return;
        }
        add.Invoke(queue, new object[] { input });
    }

    private void PositionWindow()
    {
        try
        {
            using var find = Process.Start(new ProcessStartInfo
            {
                FileName = "xdotool",
                ArgumentList = { "search", "--name", "Stardew Valley" },
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            });
            if (find is null)
            {
                this.windowPositioned = true;
                return;
            }
            string output = find.StandardOutput.ReadToEnd();
            find.WaitForExit(5000);
            string? id = output.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();
            if (string.IsNullOrWhiteSpace(id))
                return;
            this.windowPositioned = true;
            RunXdotool("windowmove", id, "0", "0");
            RunXdotool("windowsize", id, "1600", "900");
            RunXdotool("windowfocus", id);
            this.Monitor.Log($"positioned game window {id} at 0,0 1600x900", LogLevel.Info);
        }
        catch (Exception ex)
        {
            this.windowPositioned = true;
            this.Monitor.Log($"could not position game window: {ex.Message}", LogLevel.Warn);
        }
    }

    private static void RunXdotool(params string[] args)
    {
        var info = new ProcessStartInfo
        {
            FileName = "xdotool",
            UseShellExecute = false,
            RedirectStandardError = true,
            RedirectStandardOutput = true
        };
        foreach (string arg in args)
            info.ArgumentList.Add(arg);
        using Process? process = Process.Start(info);
        process?.WaitForExit(5000);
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

    private static void ClearHudMessages()
    {
        FieldInfo? field = typeof(Game1).GetField("hudMessages", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
        if (field?.GetValue(null) is IList<HUDMessage> messages)
            messages.Clear();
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
                Environment.Exit(1);
                return;
            }
            process.WaitForExit(10000);
            if (process.ExitCode == 0)
                this.Monitor.Log($"saved screenshot {path} activeMenu={Game1.activeClickableMenu?.GetType().Name ?? "none"} location={Game1.currentLocation?.NameOrUniqueName}", LogLevel.Info);
            else
            {
                this.Monitor.Log($"import failed: {process.StandardError.ReadToEnd()}", LogLevel.Error);
                Environment.Exit(1);
            }
        }
        catch (Exception ex)
        {
            this.Monitor.Log($"screenshot {name} failed: {ex}", LogLevel.Error);
            Environment.Exit(1);
        }
    }
}
