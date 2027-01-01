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
using StardewQol.CaptureShared;
using StardewValley;
using StardewValley.Tools;
using StardewValley.Menus;

namespace StardewQol.CandyCapture;

/// <summary>Test-only SMAPI mod that loads a fixed save, plays the Candy Hunt and takes screenshots on Xvfb.</summary>
public sealed class CaptureMod : Mod
{
    private const string CandyMarker = "cjber.StardewQol/CandyHunt/candy";
    private const string FinaleMarker = "cjber.StardewQol/CandyHunt/finale";
    private const string PlayedDateKey = "cjber.StardewQol/CandyHunt/playedDate";
    private const int Goal = 6;
    private const int MaxSweetRetries = 6;
    // Farmer's tile, and how far to the side an onlooker stands: the benches under the autumn bushes, then the
    // tree and pumpkin at the edge of the town square.
    private static readonly (string Shot, int X, int Y, int Onlooker)[] LeadScenes =
    {
        ("candy-lead", 48, 77, 4),
        ("candy-lead-alt", 35, 64, -4),
    };

    private static readonly TimeSpan SweetPickupTimeout = TimeSpan.FromSeconds(10);

    private readonly string? outputDir = Environment.GetEnvironmentVariable("SQ_CAPTURE_OUT");

    private DateTime titleSeenAt;
    private bool worldRequested;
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
    private int leadIndex;
    private DateTime leadDeadline;
    private int timeBeforeLead;
    private int sweetRetries;
    private int sweetTargetIndex = -1;
    private DateTime sweetDeadline;

    public override void Entry(IModHelper helper)
    {
        if (int.TryParse(Environment.GetEnvironmentVariable("SQ_CAPTURE_X"), out int x))
            this.warpX = x;
        if (int.TryParse(Environment.GetEnvironmentVariable("SQ_CAPTURE_Y"), out int y))
            this.warpY = y;

        helper.Events.GameLoop.UpdateTicked += (_, _) => this.OnUpdateTicked();
    }

    private void OnUpdateTicked()
    {
        if (!this.worldRequested && Game1.activeClickableMenu is TitleMenu)
        {
            if (this.titleSeenAt == default)
                this.titleSeenAt = DateTime.UtcNow;
            if (DateTime.UtcNow - this.titleSeenAt < TimeSpan.FromSeconds(2))
                return;
            this.Monitor.Log("creating a new game", LogLevel.Info);
            this.worldRequested = NewWorld.TryCreate(coop: false);
            return;
        }

        if (!this.windowPositioned && Game1.game1 is not null)
            this.PositionWindow();

        // A new game resets the options, so the pointer setting is applied once the world exists.
        if (Game1.options is not null)
            Game1.options.hardwareCursor = true;

        if (!this.saveLoaded && Context.IsWorldReady && Game1.activeClickableMenu is null && Game1.player is not null)
        {
            this.saveLoaded = true;
            CaptureDisplay.Fill();
            this.step = 0;
            this.stepAt = DateTime.UtcNow + TimeSpan.FromSeconds(4);
            this.Monitor.Log(
                $"world ready; location={Game1.currentLocation?.NameOrUniqueName} tile={Game1.player.TilePoint.X},{Game1.player.TilePoint.Y} date={Game1.currentSeason} {Game1.dayOfMonth} time={Game1.timeOfDay}",
                LogLevel.Info);
        }

        if (!this.saveLoaded)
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
                this.PrepareRequestShot();
                this.step = 3;
                this.stepAt = DateTime.UtcNow + TimeSpan.FromSeconds(3.0);
                break;
            case 3:
                this.TakeScreenshot("candy-villager-wish");
                Game1.viewportFreeze = false;
                CloseOverlays();
                this.GiveTreat(1);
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
            case 20:
                this.StageLeadHandover();
                this.step = 21;
                this.stepAt = DateTime.UtcNow + TimeSpan.FromSeconds(1.0);
                break;
            case 21:
                FrameLeadHandover();
                this.DeliverRequest();
                // The thank-you dialogue would cover the villager's reaction.
                CloseOverlays();
                ClearHudMessages();
                this.leadDeadline = DateTime.UtcNow + TimeSpan.FromSeconds(5);
                this.step = 22;
                break;
            case 22:
                this.CaptureLeadReaction();
                break;
            case 15:
                ClearHudMessages();
                this.step = 16;
                this.stepAt = DateTime.UtcNow + TimeSpan.FromSeconds(0.6);
                break;
            case 16:
                // The last drawn frame is what gets captured, so the cleared toasts have gone by now.
                this.TakeScreenshot("candy-hunt-hud");
                this.step = 20;
                this.stepAt = DateTime.UtcNow + TimeSpan.FromSeconds(0.2);
                break;
            case 8:
                this.PrepareFinaleShot();
                this.step = 17;
                this.stepAt = DateTime.UtcNow + TimeSpan.FromSeconds(1.2);
                break;
            case 17:
                // The hint toast would sit on the hotbar; the HUD panel already carries the same hint.
                ClearHudMessages();
                this.step = 9;
                this.stepAt = DateTime.UtcNow + TimeSpan.FromSeconds(0.6);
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
        Game1.dayOfMonth = 26;
        Game1.year = 1;
        Game1.setGraphicsForSeason();
        Game1.player.modData[PlayedDateKey] = $"{Game1.currentSeason.ToLowerInvariant()} {Game1.dayOfMonth} {Game1.year}";
        for (int i = 0; i < Game1.player.Items.Count; i++)
            Game1.player.Items[i] = null;
        // A believable starting kit; the free slots after it are where the collected candy lands.
        Game1.player.Items[0] = new Axe();
        Game1.player.Items[1] = new Hoe();
        Game1.player.Items[2] = new Pickaxe();
        Game1.player.Items[3] = new WateringCan();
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
        // Side by side in the open strip between the hunt panel and the dialogue box, so neither covers them.
        StageNpc(this.requestNpc, this.warpX + 1, this.warpY, 3);
        int otherX = this.warpX - 7;
        foreach (NPC other in town.characters)
        {
            if (ReferenceEquals(other, this.requestNpc) || !other.IsVillager)
                continue;
            StageNpc(other, otherX, this.warpY, 2);
            otherX += 14;
        }
        Game1.options.desiredBaseZoomLevel = 1f;
        PlacePlayer(this.warpX, this.warpY, 1);
        ClearHudMessages();
        CloseOverlays();
        Game1.viewportFreeze = true;
        Game1.viewport.X = (int)Game1.player.Position.X - 800 + 32;
        Game1.viewport.Y = (int)Game1.player.Position.Y - 358;
        this.requestNpc.checkAction(Game1.player, Game1.currentLocation);
        this.Monitor.Log($"opened request dialogue for {npcName} asking for {itemId}; activeMenu={Game1.activeClickableMenu?.GetType().Name ?? "none"}", LogLevel.Info);
    }

    // Two candidates for the lead image: at dusk a villager takes the treat they wished for, while the farmer
    // still holds up a second one. Only the first is in the gallery; the other stays in the capture folder.
    private void StageLeadHandover()
    {
        if (Game1.currentLocation is not { } town)
            return;
        (_, int x, int y, int onlooker) = LeadScenes[this.leadIndex];
        (this.requestNpcName, this.requestItemId) = this.ReadRequests()[^(this.leadIndex + 1)];
        this.requestNpc = town.characters.First(c => c.Name == this.requestNpcName);
        if (this.leadIndex == 0)
            this.timeBeforeLead = Game1.timeOfDay;
        Game1.timeOfDay = 1800;
        Game1.options.desiredBaseZoomLevel = 2f;
        // Keeps the toolbar at the bottom while the farmer stands low in the frame.
        Game1.options.pinToolbarToggle = true;
        this.GiveTreat(2);
        Game1.player.CurrentToolIndex = Game1.player.Items.ToList().FindIndex(i => i?.QualifiedItemId == this.requestItemId);
        PlacePlayer(x, y, 1);
        StageNpc(this.requestNpc, x + 1, y, 3);
        int distance = onlooker;
        foreach (NPC other in town.characters.Where(c => c.IsVillager && !ReferenceEquals(c, this.requestNpc)))
        {
            StageNpc(other, x + distance, y - 1, 2);
            // Everyone after the first onlooker stands outside the frame.
            distance += Math.Sign(onlooker) * 6;
        }
    }

    // Centres the pair between the hunt panel and the toolbar.
    private static void FrameLeadHandover()
    {
        Game1.viewportFreeze = true;
        Game1.viewport.X = (int)Game1.player.Position.X + 64 - Game1.viewport.Width / 2;
        Game1.viewport.Y = (int)Game1.player.Position.Y + 64 - Game1.viewport.Height * 78 / 100;
    }

    private void CaptureLeadReaction()
    {
        // The last drawn frame is what gets captured, so the reaction must already have shown for a frame.
        if (this.requestNpc is not { IsEmoting: true } npc || npc.CurrentEmoteIndex <= Character.happyEmote)
        {
            if (DateTime.UtcNow < this.leadDeadline)
                return;
            this.Monitor.Log($"{this.requestNpcName} did not react to the handover", LogLevel.Error);
            Environment.Exit(1);
        }
        this.TakeScreenshot(LeadScenes[this.leadIndex].Shot);
        Game1.player.Items.ReduceId(this.requestItemId, 1);
        Game1.player.CurrentToolIndex = 0;
        Game1.viewportFreeze = false;
        this.stepAt = DateTime.UtcNow + TimeSpan.FromSeconds(0.2);
        if (++this.leadIndex < LeadScenes.Length)
        {
            this.step = 20;
            return;
        }
        Game1.timeOfDay = this.timeBeforeLead;
        Game1.options.pinToolbarToggle = false;
        Game1.options.desiredBaseZoomLevel = 1f;
        this.step = 6;
    }

    // Puts the player on dry, empty ground a few tiles from the target, facing it along the row.
    private void StandBeside(Vector2 target)
    {
        GameLocation location = Game1.currentLocation;
        bool Free(int x, int y)
        {
            Vector2 tile = new(x, y);
            return location.isTileOnMap(tile) && location.isTilePassable(tile) && !location.isWaterTile(x, y)
                && !location.objects.ContainsKey(tile) && !location.terrainFeatures.ContainsKey(tile);
        }

        int tx = (int)target.X;
        int ty = (int)target.Y;
        foreach (int dy in new[] { 0, 1, -1, 2, -2 })
        {
            foreach (int dx in new[] { -3, -2, -4, 3, 2, 4 })
            {
                if (!Free(tx + dx, ty + dy))
                    continue;
                PlacePlayer(tx + dx, ty + dy, dx < 0 ? 1 : 3);
                return;
            }
        }
        this.Monitor.Log($"no dry tile near the candy at ({tx},{ty})", LogLevel.Error);
        Environment.Exit(1);
    }

    private void GiveTreat(int count)
    {
        Game1.player.addItemToInventoryBool(ItemRegistry.Create(this.requestItemId, count));
    }

    private void DeliverRequest()
    {
        if (this.requestNpc is null)
            return;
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
        if (this.sweetTargetIndex != this.collectedSweet)
        {
            this.sweetTargetIndex = this.collectedSweet;
            this.sweetRetries = 0;
            this.sweetDeadline = DateTime.UtcNow + SweetPickupTimeout;
        }
        if (this.collectedSweet == Goal - 1)
            ClearHudMessages();
        this.currentSweet = this.sweetTiles[this.collectedSweet];
        Game1.options.desiredBaseZoomLevel = 1f;
        this.PlaceNextToCandy(this.currentSweet, this.sweetRetries);
        this.Monitor.Log(
            $"moving to sweet candy {this.collectedSweet} at ({this.currentSweet.X},{this.currentSweet.Y}) from ({Game1.player.TilePoint.X},{Game1.player.TilePoint.Y}) attempt {this.sweetRetries + 1}",
            LogLevel.Info);
    }

    private void PlaceNextToCandy(Vector2 target, int attempt)
    {
        GameLocation location = Game1.currentLocation;
        List<Vector2> otherCandies = this.FindCandies()
            .Where(c => c.Tile != target)
            .Select(c => c.Tile)
            .ToList();
        bool Free(int x, int y)
        {
            Vector2 tile = new(x, y);
            return location.isTileOnMap(tile) && location.isTilePassable(tile) && !location.isWaterTile(x, y)
                && !location.objects.ContainsKey(tile) && !location.terrainFeatures.ContainsKey(tile)
                && !location.characters.Any(c => c.TilePoint.X == x && c.TilePoint.Y == y);
        }
        bool SafeFree(int x, int y)
        {
            return Free(x, y)
                && !otherCandies.Any(c => Math.Abs(c.X - x) <= 1 && Math.Abs(c.Y - y) <= 1);
        }

        int candyX = (int)target.X;
        int candyY = (int)target.Y;
        (int x, int y) = CandyStaging.PickPickupTile(candyX, candyY, SafeFree, attempt);
        if (x == candyX && y == candyY)
            (x, y) = CandyStaging.PickPickupTile(candyX, candyY, Free, attempt);
        int dx = candyX - x;
        int dy = candyY - y;
        int facing = dx < 0 ? 3 : dx > 0 ? 1 : dy < 0 ? 0 : dy > 0 ? 2 : 0;
        PlacePlayer(x, y, facing);
    }

    private void CheckSweetPickup()
    {
        bool stillThere = this.FindCandies().Any(c => c.Tile == this.currentSweet);
        if (stillThere)
        {
            this.sweetRetries++;
            if (this.sweetRetries > MaxSweetRetries || DateTime.UtcNow >= this.sweetDeadline)
            {
                Point playerTile = Game1.player.TilePoint;
                this.Monitor.Log(
                    $"sweet candy at ({this.currentSweet.X},{this.currentSweet.Y}) was not collected after {this.sweetRetries} tries (player at {playerTile.X},{playerTile.Y}, menu={Game1.activeClickableMenu?.GetType().Name ?? "none"}); stopping",
                    LogLevel.Error);
                Environment.Exit(1);
                return;
            }
            this.Monitor.Log(
                $"sweet candy at ({this.currentSweet.X},{this.currentSweet.Y}) still present; retrying ({this.sweetRetries}/{MaxSweetRetries})",
                LogLevel.Warn);
            this.step = 6;
            this.stepAt = DateTime.UtcNow + TimeSpan.FromSeconds(0.5);
            return;
        }
        this.collectedSweet++;
        this.Monitor.Log($"collected sweet candy {this.collectedSweet}/{Goal}; money={Game1.player.Money}", LogLevel.Info);
        if (this.collectedSweet == 3)
        {
            // Stand a few tiles from the next candy so it is in view, with three already in the bag.
            Vector2 next = this.sweetTiles[3];
            this.StandBeside(next);
            this.step = 15;
            this.stepAt = DateTime.UtcNow + TimeSpan.FromSeconds(1.5);
            return;
        }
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
