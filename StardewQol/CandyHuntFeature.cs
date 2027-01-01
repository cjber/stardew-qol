using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewQol.Core;
using StardewValley;
using StardewValley.Buffs;
using StardewValley.GameData.Objects;
using StardewObject = StardewValley.Object;

namespace StardewQol;

/// <summary>The Trick-or-Treat Candy Hunt: hidden candy in Pelican Town the day before Spirit's Eve, villager wishes, a Great Pumpkin finale and co-op.</summary>
internal sealed class CandyHuntFeature
{
    /// <summary>A text-only toast: the hunt's messages have no item to show, so the icon box stays out.</summary>
    private static HUDMessage NoIconMessage(string text, float duration)
    {
        HUDMessage message = HUDMessage.ForCornerTextbox(text);
        message.timeLeft = duration;
        return message;
    }

    private static CandyHuntFeature? instance;

    private readonly ModEntry mod;
    private readonly CandyHuntSession _session = new();
    private readonly Dictionary<Vector2, string> _spawned = new();
    private GameLocation? _huntLocation;
    private Vector2? _finaleTile;
    private Vector2? _remoteFinaleTile;
    private long _lastTick;
    private Vector2? _pendingPickup;
    private long _pendingPickupTick;
    private double _curseRemaining;

    public CandyHuntFeature(ModEntry mod)
    {
        this.mod = mod;
        instance = this;
    }

    private CandyHuntConfig Config => mod.Config.CandyHunt;

    internal void Register(Harmony harmony)
    {
        // SMAPI has no event for talking to an NPC, so NPC.checkAction is patched to answer villager wishes.
        harmony.Patch(
            AccessTools.Method(typeof(NPC), nameof(NPC.checkAction), new[] { typeof(Farmer), typeof(GameLocation) }),
            prefix: new HarmonyMethod(typeof(CandyHuntFeature), nameof(BeforeNpcCheckAction)));
    }

    internal void RegisterEvents()
    {
        var helper = mod.Helper;
        helper.Events.Content.AssetRequested += OnAssetRequested;
        helper.Events.GameLoop.DayStarted += OnDayStarted;
        helper.Events.GameLoop.DayEnding += OnDayEnding;
        helper.Events.GameLoop.SaveLoaded += OnSaveLoaded;
        helper.Events.GameLoop.ReturnedToTitle += OnReturnedToTitle;
        helper.Events.GameLoop.UpdateTicked += OnUpdateTicked;
        helper.Events.Player.Warped += OnWarped;
        helper.Events.World.ObjectListChanged += OnObjectListChanged;
        helper.Events.Display.RenderedHud += OnRenderedHud;
        helper.Events.Multiplayer.ModMessageReceived += OnModMessageReceived;

        helper.ConsoleCommands.Add("trick_or_treat_start", mod.T(CandyHuntText.CommandStartDescription), (_, _) => CommandStart());
        helper.ConsoleCommands.Add("trick_or_treat_stop", mod.T(CandyHuntText.CommandStopDescription), (_, _) => CommandStop());
        helper.ConsoleCommands.Add("trick_or_treat_reset", mod.T(CandyHuntText.CommandResetDescription), (_, _) => CommandReset());
    }

    /// <summary>Ends a running hunt when the feature is switched off.</summary>
    internal void OnEnabledChanged()
    {
        if (Config.Enabled)
            return;
        if (Context.IsMainPlayer)
        {
            CancelHunt(notify: false);
            return;
        }
        _session.Reset();
        _pendingPickup = null;
        _remoteFinaleTile = null;
        ClearCurse();
    }

    private void OnAssetRequested(object? sender, AssetRequestedEventArgs e)
    {
        // The item stays registered even when the hunt is off, so a Cursed Candy already in a save keeps loading.
        if (e.NameWithoutLocale.IsEquivalentTo(CandyHuntRules.CursedCandyTexture))
        {
            e.LoadFromModFile<Texture2D>("assets/cursed-candy.png", AssetLoadPriority.Exclusive);
        }
        else if (e.NameWithoutLocale.IsEquivalentTo("Data/Objects"))
        {
            e.Edit(asset =>
            {
                var data = asset.AsDictionary<string, ObjectData>().Data;
                data[CandyHuntRules.CursedCandyId] = new ObjectData
                {
                    Name = "Cursed Candy",
                    DisplayName = mod.T(CandyHuntText.ItemCursedName),
                    Description = mod.T(CandyHuntText.ItemCursedDescription),
                    Type = "Basic",
                    Category = StardewObject.sellAtPierresAndMarnies,
                    Price = 0,
                    Texture = CandyHuntRules.CursedCandyTexture,
                    SpriteIndex = 0,
                    Edibility = -300,
                    ContextTags = new List<string> { "color_purple", "candy_item" },
                };
            });
        }
    }

    private static string ItemName(string qualifiedId)
    {
        try
        {
            return ItemRegistry.GetDataOrErrorItem(qualifiedId).DisplayName;
        }
        catch
        {
            return qualifiedId;
        }
    }

    private string TierName(CandyTier tier)
    {
        return tier switch
        {
            CandyTier.Prankster => mod.T(CandyHuntText.TierPrankster),
            CandyTier.SpiritsFavourite => mod.T(CandyHuntText.TierFavourite),
            _ => mod.T(CandyHuntText.TierTrickster),
        };
    }

    private string DirectionLabel(string direction)
    {
        return direction switch
        {
            "north" => mod.T(CandyHuntText.DirectionNorth),
            "south" => mod.T(CandyHuntText.DirectionSouth),
            "east" => mod.T(CandyHuntText.DirectionEast),
            "west" => mod.T(CandyHuntText.DirectionWest),
            "north-east" => mod.T(CandyHuntText.DirectionNorthEast),
            "north-west" => mod.T(CandyHuntText.DirectionNorthWest),
            "south-east" => mod.T(CandyHuntText.DirectionSouthEast),
            "south-west" => mod.T(CandyHuntText.DirectionSouthWest),
            _ => mod.T(CandyHuntText.DirectionHere),
        };
    }

    private string FormatCollectMessage(string itemName, int collected, int goal, int score)
    {
        return mod.T(CandyHuntText.MessageCollect, new { item = itemName, collected, goal, score });
    }

    private string FormatCursedMessage(int penalty, int seconds, int score)
    {
        return mod.T(CandyHuntText.MessageCursed, new { penalty, seconds, score });
    }

    private string FormatWinMessage(string prizeDescription, CandyTier tier, int score, bool foundFinale, bool finaleMissed)
    {
        bool noPrize = string.IsNullOrWhiteSpace(prizeDescription);
        string key = foundFinale
            ? (noPrize ? CandyHuntText.MessageWinFinaleNoPrize : CandyHuntText.MessageWinFinale)
            : finaleMissed
                ? (noPrize ? CandyHuntText.MessageWinFinaleMissedNoPrize : CandyHuntText.MessageWinFinaleMissed)
                : (noPrize ? CandyHuntText.MessageWinNoPrize : CandyHuntText.MessageWin);
        return mod.T(key, new { score, tier = TierName(tier), prize = prizeDescription });
    }

    private string FormatLoseMessage(int collected, int goal, int score)
    {
        return mod.T(CandyHuntText.MessageLose, new { collected, goal, score });
    }


    private static bool InTown(GameLocation? location)
    {
        return location != null && string.Equals(location.Name, "Town", StringComparison.OrdinalIgnoreCase);
    }

    private static string? StoredDate()
    {
        return Game1.player != null && Game1.player.modData.TryGetValue(CandyHuntRules.PlayedDateKey, out string value)
            ? value
            : null;
    }

    private void OnDayStarted(object? sender, DayStartedEventArgs e)
    {
        if (!Config.Enabled)
            return;
        if (Context.IsMainPlayer)
        {
            if (!_session.Active || !InTown(Game1.currentLocation))
                ResetActiveState();
            CleanupStaleCandies();
        }
        if (Game1.player == null)
            return;
        if (CandyHuntRules.IsHuntDay(Game1.currentSeason, Game1.dayOfMonth))
        {
            Game1.addHUDMessage(NoIconMessage(mod.T(CandyHuntText.MessageDay, new
            {
                start = Game1.getTimeOfDayString(CandyHuntRules.StartTime),
                end = Game1.getTimeOfDayString(CandyHuntRules.EndTime),
            }), 6000f));
        }
    }

    private void OnDayEnding(object? sender, DayEndingEventArgs e)
    {
        if (!Config.Enabled)
            return;
        bool wasActive = _session.Active;
        if (Context.IsMainPlayer)
        {
            ResetActiveState();
            if (wasActive)
                BroadcastState();
        }
        else
        {
            _session.Reset();
            _pendingPickup = null;
            _remoteFinaleTile = null;
            ClearCurse();
        }
    }

    private void OnSaveLoaded(object? sender, SaveLoadedEventArgs e)
    {
        _session.Reset();
        _spawned.Clear();
        _huntLocation = null;
        _finaleTile = null;
        _remoteFinaleTile = null;
        _pendingPickup = null;
        ClearCurse();
        if (!Context.IsMainPlayer)
            return;
        CleanupStaleCandies();
    }

    private void OnReturnedToTitle(object? sender, ReturnedToTitleEventArgs e)
    {
        _session.Reset();
        _spawned.Clear();
        _huntLocation = null;
        _finaleTile = null;
        _remoteFinaleTile = null;
        _pendingPickup = null;
        ClearCurse();
    }

    private void OnWarped(object? sender, WarpedEventArgs e)
    {
        if (!Config.Enabled || !e.IsLocalPlayer || !Context.IsWorldReady)
            return;
        _pendingPickup = null;
        if (!Context.IsMainPlayer)
            return;
        if (_session.Active)
        {
            if (!InTown(e.NewLocation))
            {
                if (_session.Stage == CandyHuntStages.Finale)
                {
                    mod.Monitor.Log("Candy hunt finale ended early because the player left Pelican Town.", LogLevel.Info);
                    CompleteHunt(foundFinale: false, finaleMissed: true);
                }
                else
                {
                    CancelHunt(notify: true);
                }
            }
        }
    }

    private void OnUpdateTicked(object? sender, UpdateTickedEventArgs e)
    {
        if (!Context.IsWorldReady || Game1.player == null)
        {
            _lastTick = e.Ticks;
            return;
        }

        long previousTick = _lastTick;
        _lastTick = e.Ticks;
        if (!Config.Enabled)
            return;
        double delta = Math.Clamp((e.Ticks - previousTick) / 60.0, 0.0, 1.0);

        if (_curseRemaining > 0 && Game1.activeClickableMenu == null && !Game1.eventUp)
        {
            _curseRemaining -= delta;
            if (_curseRemaining <= 0)
            {
                _curseRemaining = 0;
                Game1.player.buffs.Remove(CandyHuntRules.CursedBuffId);
            }
        }

        if (Context.IsMainPlayer)
        {
            if (!_session.Active)
            {
                // IsPlayerFree is briefly true while fadeToBlack is set between chained Town events.
                if (e.IsMultipleOf(30) && Context.IsPlayerFree && !Game1.fadeToBlack)
                    TryAutoStart(Game1.currentLocation);
                return;
            }

            if (_huntLocation == null || !ReferenceEquals(Game1.currentLocation, _huntLocation))
            {
                if (!InTown(Game1.currentLocation))
                {
                    if (_session.Stage == CandyHuntStages.Finale)
                        CompleteHunt(foundFinale: false, finaleMissed: true);
                    else
                        CancelHunt(notify: true);
                    return;
                }
                _huntLocation = Game1.currentLocation;
            }

            if (Game1.activeClickableMenu == null && !Game1.eventUp)
            {
                _session.Advance(delta);
                CheckPickups();
                if (_session.Active)
                {
                    if (_session.Stage == CandyHuntStages.Candy && _session.RemainingSeconds <= 0)
                        TimeoutHunt();
                    else if (_session.Stage == CandyHuntStages.Finale && _session.FinaleRemainingSeconds <= 0)
                        CompleteHunt(foundFinale: false, finaleMissed: true);
                }
            }

            if (!_session.Active)
                return;
            if (e.IsMultipleOf(60))
            {
                TopUpRequests();
                BroadcastState();
            }
            return;
        }

        if (!_session.Active)
            return;
        if (Game1.activeClickableMenu == null && !Game1.eventUp)
        {
            _session.Advance(delta);
            CheckClientPickups(e.Ticks);
        }
    }

    private void TryAutoStart(GameLocation? location)
    {
        if (!Config.Enabled || !Context.IsMainPlayer || _session.Active || Game1.player == null || location == null || !InTown(location))
            return;
        bool festival = Game1.CurrentEvent != null || Game1.eventUp;
        if (CandyHuntRules.CanStartToday(Game1.currentSeason, Game1.dayOfMonth, Game1.year, Game1.timeOfDay, StoredDate(), inTown: true, festivalActive: festival))
            StartHunt(location);
    }

    private void StartHunt(GameLocation location)
    {
        if (!Config.Enabled || !Context.IsMainPlayer || _session.Active || Game1.player == null || !InTown(location))
            return;

        List<CandyTile> candidates = CollectCandidateTiles(location);
        Random rng = new(Game1.random.Next());
        IReadOnlyList<CandyTile> spots = CandyHuntRules.PickSpots(candidates, CandyHuntRules.HiddenCandyCount(Config.CandyGoal), rng);
        if (spots.Count < Config.CandyGoal)
        {
            mod.Monitor.Log(mod.T(CandyHuntText.ConsoleTooFewSpots, new { count = spots.Count, goal = Config.CandyGoal }), LogLevel.Error);
            return;
        }

        int cursedCount = Math.Min(CandyHuntRules.CursedCandyCount, Math.Max(0, spots.Count - Config.CandyGoal));
        int sweetCount = spots.Count - cursedCount;
        IReadOnlyList<string> candyIds = CandyHuntRules.PickHuntCandyIds(sweetCount, cursedCount, rng);
        _session.Reset();
        _spawned.Clear();
        _finaleTile = null;
        _remoteFinaleTile = null;
        _huntLocation = location;
        _pendingPickup = null;
        ClearCurse();

        for (int i = 0; i < spots.Count && i < candyIds.Count; i++)
            SpawnCandy(location, spots[i], candyIds[i]);

        if (_spawned.Count < Config.CandyGoal)
        {
            int placed = _spawned.Count;
            ResetActiveState();
            mod.Monitor.Log(mod.T(CandyHuntText.ConsoleTooFewCandies, new { count = placed, goal = Config.CandyGoal }), LogLevel.Error);
            return;
        }

        IEnumerable<string> hiddenSweet = _spawned.Values.Where(id => id != CandyHuntRules.CursedCandyItemId);
        IReadOnlyList<CandyRequest> requests = CandyHuntRules.PickRequests(CollectTownVillagers(location), CandyHuntRules.RequestCount, hiddenSweet, rng);
        _session.Start(Config.CandyGoal, Config.HuntSeconds, requests);
        Game1.player.modData[CandyHuntRules.PlayedDateKey] = CandyHuntRules.DateKey(Game1.currentSeason, Game1.dayOfMonth, Game1.year);
        BroadcastState();
        Game1.playSound("dwop");
        Game1.addHUDMessage(NoIconMessage(mod.T(CandyHuntText.MessageStart, new
        {
            goal = _session.Goal,
            time = CandyHuntRules.FormatTime(_session.TotalSeconds),
        }), 6000f));
        mod.Monitor.Log($"Started candy hunt with {_spawned.Count} candies ({requests.Count} wishes, goal {Config.CandyGoal}, {Config.HuntSeconds}s) at {string.Join(", ", _spawned.Keys.Select(t => $"({t.X},{t.Y})"))}.", LogLevel.Info);
    }

    private static List<CandyVillager> CollectTownVillagers(GameLocation location)
    {
        List<CandyVillager> villagers = new();
        foreach (NPC npc in location.characters)
        {
            if (!npc.IsVillager)
                continue;
            string displayName = string.IsNullOrWhiteSpace(npc.displayName) ? npc.Name : npc.displayName;
            villagers.Add(new CandyVillager(npc.Name, displayName));
        }
        return villagers;
    }

    /// <summary>Sweets a new wish can ask for: still hidden, or already carried by a player in town.</summary>
    private IEnumerable<string> ObtainableSweets(GameLocation location)
    {
        foreach (string id in _spawned.Values)
        {
            if (id != CandyHuntRules.CursedCandyItemId)
                yield return id;
        }
        foreach (Farmer farmer in location.farmers)
        {
            foreach (Item? item in farmer.Items)
            {
                if (item != null && item.Stack > 0 && CandyHuntRules.CandyItemIds.Contains(item.QualifiedItemId, StringComparer.Ordinal))
                    yield return item.QualifiedItemId;
            }
        }
    }

    /// <summary>Gives open wishes to villagers who reach town after the hunt started.</summary>
    private void TopUpRequests()
    {
        if (_huntLocation == null)
            return;
        IReadOnlyList<CandyRequest> added = _session.TopUpRequests(
            CollectTownVillagers(_huntLocation),
            CandyHuntRules.RequestCount,
            ObtainableSweets(_huntLocation),
            Game1.random);
        if (added.Count > 0)
            mod.Monitor.Log($"Added {added.Count} villager wish(es) as villagers arrived in town (total {_session.Requests.Count}).", LogLevel.Debug);
    }

    private bool SpawnCandy(GameLocation location, CandyTile spot, string qualifiedId)
    {
        Vector2 tile = new(spot.X, spot.Y);
        if (location.objects.ContainsKey(tile))
            return false;
        if (ItemRegistry.Create(qualifiedId, 1, 0, allowNull: true) is not StardewObject candy)
            return false;
        candy.TileLocation = tile;
        candy.modData[CandyHuntRules.CandyMarkerKey] = qualifiedId;
        location.objects.Add(tile, candy);
        _spawned[tile] = qualifiedId;
        return true;
    }

    private List<CandyTile> CollectCandidateTiles(GameLocation town)
    {
        HashSet<CandyTile> seen = new();
        List<CandyTile> candidates = new();
        int playerX = Game1.player?.TilePoint.X ?? -999;
        int playerY = Game1.player?.TilePoint.Y ?? -999;
        CandyArea bounds = new(0, 0, town.map.Layers[0].LayerWidth, town.map.Layers[0].LayerHeight);
        HashSet<CandyTile> reachable = CandyHuntRules.ReachableTiles(
            new CandyTile(playerX, playerY),
            bounds,
            spot => IsWalkableForPath(town, spot));
        foreach (CandyArea area in CandyHuntRules.HideAreas)
        {
            for (int y = area.Y; y < area.Y + area.Height; y++)
            {
                for (int x = area.X; x < area.X + area.Width; x++)
                {
                    CandyTile spot = new(x, y);
                    if (!seen.Add(spot))
                        continue;
                    if (!reachable.Contains(spot))
                        continue;
                    if (CandyHuntRules.IsWithinPickupRange(playerX, playerY, x, y))
                        continue;
                    if (IsGoodHideTile(town, x, y))
                        candidates.Add(spot);
                }
            }
        }
        return candidates;
    }

    private static bool IsWalkableForPath(GameLocation location, CandyTile spot)
    {
        Vector2 tile = new(spot.X, spot.Y);
        if (!location.isTileOnMap(tile))
            return false;
        if (location.isWaterTile(spot.X, spot.Y))
            return false;
        if (!location.isTilePassable(tile))
            return false;
        if (!location.isTileLocationOpen(new xTile.Dimensions.Location(spot.X, spot.Y)))
            return false;
        if (location.objects.ContainsKey(tile))
            return false;
        return true;
    }

    private static bool IsGoodHideTile(GameLocation location, int x, int y)
    {
        CandyTile spot = new(x, y);
        Vector2 tile = new(x, y);
        if (!IsWalkableForPath(location, spot) || location.terrainFeatures.ContainsKey(tile))
            return false;
        if (location.doesTileHaveProperty(x, y, "Action", "Buildings") != null
            || location.doesTileHaveProperty(x, y, "TouchAction", "Buildings") != null
            || location.doesTileHaveProperty(x, y, "Warp", "Buildings") != null
            || location.doesTileHaveProperty(x, y, "Action", "Back") != null
            || location.doesTileHaveProperty(x, y, "TouchAction", "Back") != null)
            return false;
        foreach (NPC npc in location.characters)
        {
            if (npc.TilePoint.X == x && npc.TilePoint.Y == y)
                return false;
        }

        bool hasNeighbor = false;
        foreach (Vector2 offset in new[] { new Vector2(1, 0), new Vector2(-1, 0), new Vector2(0, 1), new Vector2(0, -1) })
        {
            Vector2 neighbor = tile + offset;
            if (IsWalkableForPath(location, new CandyTile((int)neighbor.X, (int)neighbor.Y)))
            {
                hasNeighbor = true;
                break;
            }
        }
        return hasNeighbor;
    }

    private void CheckPickups()
    {
        if (!_session.Active || _huntLocation == null || Game1.player == null)
            return;
        Point playerTile = Game1.player.TilePoint;
        if (_session.Stage == CandyHuntStages.Finale)
        {
            if (_finaleTile.HasValue && CandyHuntRules.IsWithinPickupRange(playerTile.X, playerTile.Y, (int)_finaleTile.Value.X, (int)_finaleTile.Value.Y))
                CollectFinale(Game1.player);
            return;
        }
        if (_spawned.Count == 0)
            return;
        Vector2? found = null;
        foreach (Vector2 tile in _spawned.Keys)
        {
            if (CandyHuntRules.IsWithinPickupRange(playerTile.X, playerTile.Y, (int)tile.X, (int)tile.Y))
            {
                found = tile;
                break;
            }
        }
        if (found.HasValue)
            CollectCandy(found.Value, Game1.player, grantItem: true);
    }

    private void CheckClientPickups(long ticks)
    {
        if (!_session.Active || Game1.player == null)
            return;
        Vector2? found = FindNearbyPickup(Game1.currentLocation, Game1.player.TilePoint, _remoteFinaleTile);
        if (!found.HasValue)
        {
            _pendingPickup = null;
            return;
        }
        if (_pendingPickup == found && ticks - _pendingPickupTick < 30)
            return;
        _pendingPickup = found;
        _pendingPickupTick = ticks;
        SendMessage(
            new CandyPickupMessage { X = (int)found.Value.X, Y = (int)found.Value.Y },
            CandyMessageTypes.Pickup);
    }

    private static Vector2? FindNearbyPickup(GameLocation location, Point playerTile, Vector2? finaleTile)
    {
        if (!InTown(location))
            return null;
        if (finaleTile.HasValue && CandyHuntRules.IsWithinPickupRange(playerTile.X, playerTile.Y, (int)finaleTile.Value.X, (int)finaleTile.Value.Y))
            return finaleTile;
        foreach (KeyValuePair<Vector2, StardewObject> pair in location.objects.Pairs)
        {
            if (pair.Value == null || !pair.Value.modData.ContainsKey(CandyHuntRules.CandyMarkerKey))
                continue;
            if (CandyHuntRules.IsWithinPickupRange(playerTile.X, playerTile.Y, (int)pair.Key.X, (int)pair.Key.Y))
                return pair.Key;
        }
        return null;
    }

    private void CollectCandy(Vector2 tile, Farmer? collector, bool grantItem)
    {
        if (!_session.Active || _huntLocation == null || !_spawned.Remove(tile, out string? itemId))
            return;
        _huntLocation.objects.Remove(tile);

        if (itemId == CandyHuntRules.CursedCandyItemId)
        {
            CollectCursedCandy(tile, collector, grantItem);
            return;
        }

        Item item = ItemRegistry.Create(itemId, 1);
        bool isHostCollector = collector != null && ReferenceEquals(collector, Game1.player);
        if (grantItem && isHostCollector && collector != null)
        {
            bool added = Game1.player.addItemToInventoryBool(item);
            if (!added)
                Game1.createItemDebris(item, Game1.player.Position, Game1.player.FacingDirection, Game1.currentLocation);
        }

        int collected = _session.Collect(CandyHuntRules.ScorePerCandy);
        int score = _session.Score;
        if (grantItem && collector != null && !isHostCollector)
        {
            SendMessage(
                new CandyCollectedMessage
                {
                    ItemId = itemId,
                    Collected = collected,
                    Goal = _session.Goal,
                    Score = score,
                },
                CandyMessageTypes.Collected,
                collector.UniqueMultiplayerID);
        }

        if (collector == null || isHostCollector)
        {
            Game1.playSound("coin");
            Game1.addHUDMessage(NoIconMessage(FormatCollectMessage(item.DisplayName, collected, _session.Goal, score), 3500f));
        }

        mod.Monitor.Log($"Collected {item.DisplayName} at ({tile.X},{tile.Y}) ({collected}/{_session.Goal}, score {score}).", LogLevel.Info);
        if (_session.HasWon)
        {
            StartFinale();
            return;
        }
        BroadcastState();
    }

    private void CollectCursedCandy(Vector2 tile, Farmer? collector, bool grantItem)
    {
        _session.CollectCursed(CandyHuntRules.CursedPenalty);
        int score = _session.Score;
        bool isHostCollector = collector != null && ReferenceEquals(collector, Game1.player);
        if (grantItem && collector != null && !isHostCollector)
        {
            SendMessage(
                new CandyCollectedMessage
                {
                    ItemId = CandyHuntRules.CursedCandyItemId,
                    Collected = _session.Collected,
                    Goal = _session.Goal,
                    Score = score,
                    Cursed = true,
                    CurseSeconds = CandyHuntRules.CurseSeconds,
                },
                CandyMessageTypes.Collected,
                collector.UniqueMultiplayerID);
        }
        if (collector == null || isHostCollector)
        {
            ApplyCurse(CandyHuntRules.CurseSeconds);
            Game1.playSound("cancel");
            Game1.addHUDMessage(NoIconMessage(FormatCursedMessage(CandyHuntRules.CursedPenalty, CandyHuntRules.CurseSeconds, score), 5000f));
        }
        mod.Monitor.Log($"Collected Cursed Candy at ({tile.X},{tile.Y}) (score {score}, cursed for {CandyHuntRules.CurseSeconds}s).", LogLevel.Info);
        BroadcastState();
    }

    private void ApplyCurse(int seconds)
    {
        if (seconds <= 0 || Game1.player == null)
            return;
        _curseRemaining = Math.Max(_curseRemaining, seconds);
        BuffEffects effects = new();
        effects.Speed.Value = -2f;
        Texture2D icon = mod.Helper.GameContent.Load<Texture2D>(CandyHuntRules.CursedCandyTexture);
        Buff buff = new(
            CandyHuntRules.CursedBuffId,
            mod.T(CandyHuntText.ItemCursedName),
            mod.T(CandyHuntText.BuffCursedName),
            seconds * 1000,
            icon,
            0,
            effects,
            isDebuff: true,
            mod.T(CandyHuntText.BuffCursedName),
            mod.T(CandyHuntText.BuffCursedDescription));
        buff.visible = true;
        Game1.player.buffs.Remove(CandyHuntRules.CursedBuffId);
        Game1.player.applyBuff(buff);
    }

    private void ClearCurse()
    {
        _curseRemaining = 0;
        if (Game1.player != null)
            Game1.player.buffs.Remove(CandyHuntRules.CursedBuffId);
    }

    private void StartFinale()
    {
        if (_huntLocation == null || Game1.player == null || _session.Stage != CandyHuntStages.Candy)
            return;
        RemoveSpawnedCandies();
        List<CandyTile> candidates = CollectCandidateTiles(_huntLocation);
        Random rng = new(Game1.random.Next());
        CandyTile? spot = CandyHuntRules.PickFinaleSpot(
            candidates,
            Game1.player.TilePoint.X,
            Game1.player.TilePoint.Y,
            CandyHuntRules.FinaleMinDistance,
            rng);
        if (!spot.HasValue || !SpawnFinale(_huntLocation, spot.Value))
        {
            _session.FinishCandyStage(CandyHuntRules.TimeBonusPerSecond);
            CompleteHunt(foundFinale: false, finaleMissed: false);
            return;
        }
        _finaleTile = new Vector2(spot.Value.X, spot.Value.Y);
        _session.EnterFinale(CandyHuntRules.FinaleSeconds, CandyHuntRules.TimeBonusPerSecond);
        Game1.playSound("dwop");
        Game1.addHUDMessage(NoIconMessage(mod.T(CandyHuntText.MessageFinale, new
        {
            time = CandyHuntRules.FormatTime(CandyHuntRules.FinaleSeconds),
            bonus = CandyHuntRules.FinaleBonus,
        }), 6000f));
        BroadcastState();
        mod.Monitor.Log($"Finale started: the Great Pumpkin is at ({spot.Value.X},{spot.Value.Y}), finale {CandyHuntRules.FinaleSeconds}s, score {_session.Score}.", LogLevel.Info);
    }

    private bool SpawnFinale(GameLocation location, CandyTile spot)
    {
        Vector2 tile = new(spot.X, spot.Y);
        if (location.objects.ContainsKey(tile))
            return false;
        if (ItemRegistry.Create(CandyHuntRules.FinaleItemId, 1, 0, allowNull: true) is not StardewObject pumpkin)
            return false;
        pumpkin.TileLocation = tile;
        pumpkin.modData[CandyHuntRules.FinaleMarkerKey] = "1";
        location.objects.Add(tile, pumpkin);
        return true;
    }

    private void CollectFinale(Farmer? finder)
    {
        if (!_session.Active || _session.Stage != CandyHuntStages.Finale || _huntLocation == null || !_finaleTile.HasValue)
            return;
        Vector2 tile = _finaleTile.Value;
        if (_huntLocation.objects.TryGetValue(tile, out StardewObject? obj) && obj != null && obj.modData.ContainsKey(CandyHuntRules.FinaleMarkerKey))
            _huntLocation.objects.Remove(tile);
        _finaleTile = null;
        _session.AwardFinaleBonus(CandyHuntRules.FinaleBonus);
        mod.Monitor.Log($"The Great Pumpkin was found at ({tile.X},{tile.Y}) by {(finder?.Name ?? "the host")}; score {_session.Score}.", LogLevel.Info);
        CompleteHunt(foundFinale: true, finaleMissed: false);
    }

    private void RemoveSpawnedCandies()
    {
        if (_huntLocation != null)
        {
            foreach (Vector2 tile in _spawned.Keys)
            {
                if (_huntLocation.objects.TryGetValue(tile, out StardewObject? obj) && obj != null && obj.modData.ContainsKey(CandyHuntRules.CandyMarkerKey))
                    _huntLocation.objects.Remove(tile);
            }
        }
        _spawned.Clear();
    }

    private void OnObjectListChanged(object? sender, ObjectListChangedEventArgs e)
    {
        if (!Config.Enabled || !Context.IsMainPlayer || !_session.Active || _huntLocation == null || !ReferenceEquals(e.Location, _huntLocation))
            return;
        foreach (KeyValuePair<Vector2, StardewObject> removed in e.Removed)
        {
            if (removed.Value == null)
                continue;
            if (removed.Value.modData.ContainsKey(CandyHuntRules.FinaleMarkerKey))
            {
                if (_session.Stage == CandyHuntStages.Finale && _finaleTile == removed.Key)
                    CollectFinale(null);
                continue;
            }
            if (!removed.Value.modData.ContainsKey(CandyHuntRules.CandyMarkerKey))
                continue;
            if (_spawned.ContainsKey(removed.Key))
            {
                Farmer? collector = _huntLocation.farmers.OrderBy(f => Vector2.Distance(f.Tile, removed.Key)).FirstOrDefault();
                CollectCandy(removed.Key, collector, grantItem: false);
            }
        }
    }

    private void CompleteHunt(bool foundFinale, bool finaleMissed)
    {
        if (!_session.Active)
            return;
        int collected = _session.Collected;
        int goal = _session.Goal;
        int score = _session.Score;
        CandyTier tier = CandyHuntRules.TierForScore(score);
        CandyPrize prize = CandyHuntRules.PrizeFor(tier);
        string prizeDescription = AwardPrize(prize, payGold: true);
        ResetActiveState();
        BroadcastEnded(CandyEndKinds.Win, collected, goal, score, tier, prize, foundFinale, finaleMissed);
        string message = FormatWinMessage(prizeDescription, tier, score, foundFinale, finaleMissed);
        Game1.addHUDMessage(NoIconMessage(message, 7000f));
        Game1.playSound("achievement");
        mod.Monitor.Log($"Candy hunt won with {collected}/{goal} candies, score {score} ({TierName(tier)}), finale {foundFinale}. Prize: {(string.IsNullOrEmpty(prizeDescription) ? "none" : prizeDescription)}.", LogLevel.Info);
    }

    private string AwardPrize(CandyPrize prize, bool payGold)
    {
        if (Game1.player == null)
            return "";
        List<string> parts = new();
        AddPrizeItem(prize.ItemId, prize.ItemAmount, parts);
        AddPrizeItem(prize.BonusItemId, prize.BonusItemAmount, parts);
        if (prize.Gold > 0)
        {
            if (payGold)
                Game1.player.Money += prize.Gold;
            parts.Add(mod.T(CandyHuntText.PrizeGold, new { gold = prize.Gold }));
        }
        if (parts.Count == 0)
            return "";
        if (parts.Count == 1)
            return parts[0];
        string and = mod.T(CandyHuntText.PrizeAnd);
        if (parts.Count == 2)
            return $"{parts[0]} {and} {parts[1]}";
        return $"{string.Join(", ", parts.Take(parts.Count - 1))} {and} {parts[^1]}";
    }

    private void AddPrizeItem(string itemId, int amount, List<string> parts)
    {
        if (string.IsNullOrWhiteSpace(itemId) || amount <= 0)
            return;
        Item? prize = ItemRegistry.Create(itemId, amount, 0, allowNull: true);
        if (prize == null)
            return;
        string itemName = prize.DisplayName;
        bool added = Game1.player.addItemToInventoryBool(prize);
        if (!added)
            Game1.createItemDebris(prize, Game1.player.Position, Game1.player.FacingDirection, Game1.currentLocation);
        parts.Add(amount > 1 ? mod.T(CandyHuntText.PrizeItemCount, new { amount, item = itemName }) : itemName);
    }

    private void TimeoutHunt()
    {
        if (!_session.Active)
            return;
        int collected = _session.Collected;
        int goal = _session.Goal;
        int score = _session.Score;
        CandyTier tier = CandyHuntRules.TierForScore(score);
        ResetActiveState();
        BroadcastEnded(CandyEndKinds.Lose, collected, goal, score, tier, null, false, false);
        Game1.addHUDMessage(NoIconMessage(FormatLoseMessage(collected, goal, score), 6000f));
        Game1.playSound("cancel");
        mod.Monitor.Log($"Candy hunt timed out with {collected}/{goal} candies, score {score}.", LogLevel.Info);
    }

    private void CancelHunt(bool notify)
    {
        if (!_session.Active)
            return;
        int collected = _session.Collected;
        int goal = _session.Goal;
        int score = _session.Score;
        CandyTier tier = CandyHuntRules.TierForScore(score);
        ResetActiveState();
        BroadcastEnded(notify ? CandyEndKinds.LeftTown : CandyEndKinds.Stop, collected, goal, score, tier, null, false, false);
        if (notify)
        {
            Game1.addHUDMessage(NoIconMessage(mod.T(CandyHuntText.MessageLeftTown), 4500f));
            mod.Monitor.Log("Candy hunt ended because the player left Pelican Town.", LogLevel.Info);
        }
    }

    private void ResetActiveState()
    {
        _session.Reset();
        _pendingPickup = null;
        ClearCurse();
        GameLocation? location = _huntLocation;
        if (location != null)
        {
            List<Vector2> tiles = _spawned.Keys.ToList();
            foreach (Vector2 tile in tiles)
            {
                if (location.objects.TryGetValue(tile, out StardewObject? obj) && obj != null && obj.modData.ContainsKey(CandyHuntRules.CandyMarkerKey))
                    location.objects.Remove(tile);
            }
            if (_finaleTile.HasValue && location.objects.TryGetValue(_finaleTile.Value, out StardewObject? pumpkin) && pumpkin != null && pumpkin.modData.ContainsKey(CandyHuntRules.FinaleMarkerKey))
                location.objects.Remove(_finaleTile.Value);
        }
        _spawned.Clear();
        _finaleTile = null;
        _remoteFinaleTile = null;
        _huntLocation = null;
    }

    private void CleanupStaleCandies()
    {
        if (!Context.IsMainPlayer)
            return;
        GameLocation? town = Game1.getLocationFromName("Town");
        if (town == null)
            return;
        List<Vector2> stale = new();
        foreach (KeyValuePair<Vector2, StardewObject> pair in town.objects.Pairs)
        {
            if (pair.Value == null)
                continue;
            if (pair.Value.modData.ContainsKey(CandyHuntRules.CandyMarkerKey) || pair.Value.modData.ContainsKey(CandyHuntRules.FinaleMarkerKey))
                stale.Add(pair.Key);
        }
        foreach (Vector2 tile in stale)
        {
            if (_spawned.ContainsKey(tile) || (_finaleTile.HasValue && _finaleTile.Value == tile))
                continue;
            town.objects.Remove(tile);
        }
        if (stale.Count > 0)
            mod.Monitor.Log($"Removed {stale.Count} leftover candy object(s) from Pelican Town.", LogLevel.Debug);
    }

    private static List<string> WrapCommaList(SpriteFont font, string text, float maxWidth)
    {
        List<string> lines = new();
        string[] parts = text.Split(", ");
        string current = "";
        foreach (string part in parts)
        {
            string candidate = current.Length == 0 ? part : current + ", " + part;
            if (current.Length > 0 && font.MeasureString(candidate).X > maxWidth)
            {
                lines.Add(current + ",");
                current = part;
            }
            else
            {
                current = candidate;
            }
        }
        if (current.Length > 0)
            lines.Add(current);
        return lines;
    }

    private void OnRenderedHud(object? sender, RenderedHudEventArgs e)
    {
        if (!Config.Enabled || !_session.Active || Game1.player == null)
            return;
        if (!Context.IsMainPlayer && !InTown(Game1.currentLocation))
            return;
        bool finale = _session.Stage == CandyHuntStages.Finale;
        string title = mod.T(finale ? CandyHuntText.HudFinaleTitle : CandyHuntText.HudTitle);
        string stats = finale
            ? mod.T(CandyHuntText.HudFinaleStats, new
            {
                score = _session.Score,
                time = CandyHuntRules.FormatTime(_session.FinaleRemainingSeconds),
            })
            : mod.T(CandyHuntText.HudStats, new
            {
                collected = _session.Collected,
                goal = _session.Goal,
                score = _session.Score,
                time = CandyHuntRules.FormatTime(_session.RemainingSeconds),
            });
        SpriteFont titleFont = Game1.dialogueFont;
        SpriteFont statsFont = Game1.smallFont;
        const float titleScale = 0.65f;
        Vector2 titleSize = titleFont.MeasureString(title) * titleScale;
        Vector2 statsSize = statsFont.MeasureString(stats);
        List<(string Text, Color Color)> extraLines = new();
        if (!finale && _session.Requests.Count > 0)
        {
            List<string> parts = new();
            foreach (CandyRequest request in _session.Requests)
            {
                parts.Add(mod.T(CandyHuntText.HudRequestItem, new
                {
                    npc = request.NpcDisplayName,
                    item = ItemName(request.ItemId),
                    done = request.Fulfilled ? mod.T(CandyHuntText.HudDone) : "",
                }));
            }
            string wishText = mod.T(CandyHuntText.HudRequests, new { list = string.Join(", ", parts) });
            float maxLineWidth = Math.Max(titleSize.X, statsSize.X);
            foreach (string line in WrapCommaList(statsFont, wishText, maxLineWidth))
                extraLines.Add((line, Game1.textColor));
        }
        if (finale)
        {
            Vector2? target = Context.IsMainPlayer ? _finaleTile : _remoteFinaleTile;
            if (target.HasValue)
            {
                string direction = CandyHuntRules.CompassDirection(
                    Game1.player.TilePoint.X,
                    Game1.player.TilePoint.Y,
                    (int)target.Value.X,
                    (int)target.Value.Y);
                extraLines.Add((mod.T(CandyHuntText.HudHint, new { direction = DirectionLabel(direction) }), Game1.textColor));
            }
        }
        if (_curseRemaining > 0)
        {
            extraLines.Add((mod.T(CandyHuntText.HudCursed, new
            {
                time = CandyHuntRules.FormatTime((int)Math.Ceiling(_curseRemaining)),
            }), new Color(170, 30, 130)));
        }

        float width = Math.Max(titleSize.X, statsSize.X);
        float lineHeight = statsFont.MeasureString("Ag").Y;
        foreach ((string text, Color _) in extraLines)
            width = Math.Max(width, statsFont.MeasureString(text).X);
        int panelWidth = (int)width + 64;
        int panelHeight = (int)(titleSize.Y + statsSize.Y + extraLines.Count * lineHeight) + 44;
        int x = (Game1.uiViewport.Width - panelWidth) / 2;
        int y = 18;
        Game1.DrawBox(x, y, panelWidth, panelHeight);
        Vector2 titlePosition = new(x + (panelWidth - titleSize.X) / 2f, y + 18);
        Utility.drawTextWithShadow(e.SpriteBatch, title, titleFont, titlePosition, Game1.textColor, titleScale);
        float lineY = y + 24 + titleSize.Y;
        Vector2 statsPosition = new(x + (panelWidth - statsSize.X) / 2f, lineY);
        Utility.drawTextWithShadow(e.SpriteBatch, stats, statsFont, statsPosition, Game1.textColor, 1f);
        lineY += statsSize.Y;
        foreach ((string text, Color color) in extraLines)
        {
            Vector2 size = statsFont.MeasureString(text);
            Utility.drawTextWithShadow(e.SpriteBatch, text, statsFont, new Vector2(x + (panelWidth - size.X) / 2f, lineY), color, 1f);
            lineY += lineHeight;
        }
    }

    private void SendMessage<TMessage>(TMessage message, string messageType, long? playerId = null)
    {
        if (!Context.IsMultiplayer)
            return;
        string[] modIds = { mod.ModManifest.UniqueID };
        long[]? playerIds = playerId.HasValue ? new[] { playerId.Value } : null;
        mod.Helper.Multiplayer.SendMessage(message, messageType, modIds, playerIds);
    }

    private void BroadcastState()
    {
        if (!Context.IsMainPlayer)
            return;
        CandyTile? finale = _finaleTile.HasValue
            ? new CandyTile((int)_finaleTile.Value.X, (int)_finaleTile.Value.Y)
            : null;
        SendMessage(CandyStateMessage.From(_session, finale), CandyMessageTypes.State);
    }

    private void BroadcastEnded(string kind, int collected, int goal, int score, CandyTier tier, CandyPrize? prize, bool foundFinale, bool finaleMissed)
    {
        if (!Context.IsMainPlayer)
            return;
        SendMessage(new CandyEndedMessage
        {
            Kind = kind,
            Collected = collected,
            Goal = goal,
            Score = score,
            Tier = tier.ToString(),
            PrizeItemId = prize?.ItemId ?? "",
            PrizeAmount = prize?.ItemAmount ?? 0,
            BonusItemId = prize?.BonusItemId ?? "",
            BonusItemAmount = prize?.BonusItemAmount ?? 0,
            PrizeGold = prize?.Gold ?? 0,
            SharedWallet = Game1.player?.team.useSeparateWallets.Value == false,
            FoundFinale = foundFinale,
            FinaleMissed = finaleMissed,
        }, CandyMessageTypes.Ended);
    }

    private void OnModMessageReceived(object? sender, ModMessageReceivedEventArgs e)
    {
        if (!Config.Enabled || !string.Equals(e.FromModID, mod.ModManifest.UniqueID, StringComparison.Ordinal))
            return;
        if (Context.IsMainPlayer)
        {
            if (e.Type == CandyMessageTypes.Pickup && e.ReadAs<CandyPickupMessage>() is CandyPickupMessage request)
                HandlePickupRequest(e.FromPlayerID, request);
            else if (e.Type == CandyMessageTypes.Request && e.ReadAs<CandyHandInMessage>() is CandyHandInMessage handIn)
                HandleRequestHandIn(e.FromPlayerID, handIn);
            return;
        }
        switch (e.Type)
        {
            case CandyMessageTypes.State:
                if (e.ReadAs<CandyStateMessage>() is CandyStateMessage state)
                    HandleStateMessage(state);
                break;
            case CandyMessageTypes.Collected:
                if (e.ReadAs<CandyCollectedMessage>() is CandyCollectedMessage collected)
                    HandleCollectedMessage(collected);
                break;
            case CandyMessageTypes.RequestResult:
                if (e.ReadAs<CandyHandInResultMessage>() is CandyHandInResultMessage result)
                    HandleRequestResult(result);
                break;
            case CandyMessageTypes.Ended:
                if (e.ReadAs<CandyEndedMessage>() is CandyEndedMessage ended)
                    HandleEndedMessage(ended);
                break;
        }
    }

    private void HandlePickupRequest(long playerId, CandyPickupMessage request)
    {
        if (!_session.Active || _huntLocation == null)
            return;
        Vector2 tile = new(request.X, request.Y);
        if (!Game1.otherFarmers.TryGetValue(playerId, out Farmer? farmer) || farmer == null)
            return;
        if (!InTown(farmer.currentLocation))
            return;
        if (!CandyHuntRules.IsWithinPickupRange(farmer.TilePoint.X, farmer.TilePoint.Y, request.X, request.Y))
            return;
        if (_session.Stage == CandyHuntStages.Finale)
        {
            if (_finaleTile.HasValue && _finaleTile.Value == tile)
                CollectFinale(farmer);
            return;
        }
        if (!_spawned.ContainsKey(tile))
            return;
        CollectCandy(tile, farmer, grantItem: true);
    }

    /// <summary>The host decides a farmhand's hand-in and always answers, so the farmhand never loses a candy without credit.</summary>
    private void HandleRequestHandIn(long playerId, CandyHandInMessage message)
    {
        if (!Game1.otherFarmers.TryGetValue(playerId, out Farmer? farmer) || farmer == null)
            return;
        bool accepted = _huntLocation != null
            && InTown(farmer.currentLocation)
            && HasInventoryItem(farmer, message.ItemId)
            && _session.CompleteRequest(message.NpcName, CandyHuntRules.RequestBonus, message.ItemId);
        if (accepted)
        {
            BroadcastState();
            mod.Monitor.Log($"Farmhand {farmer.Name} delivered {ItemName(message.ItemId)} to {message.NpcName}; score {_session.Score}.", LogLevel.Info);
        }
        else
        {
            mod.Monitor.Log($"Declined {farmer.Name}'s hand-in of {ItemName(message.ItemId)} to {message.NpcName}.", LogLevel.Info);
        }
        SendMessage(new CandyHandInResultMessage
        {
            NpcName = message.NpcName,
            ItemId = message.ItemId,
            Accepted = accepted,
            Score = _session.Score,
        }, CandyMessageTypes.RequestResult, playerId);
    }

    private void HandleRequestResult(CandyHandInResultMessage message)
    {
        if (Game1.player == null)
            return;
        NPC? npc = Game1.getCharacterFromName(message.NpcName);
        string itemName = ItemName(message.ItemId);
        string npcName = npc?.displayName ?? message.NpcName;
        if (!message.Accepted)
        {
            Game1.playSound("cancel");
            Game1.addHUDMessage(NoIconMessage(mod.T(CandyHuntText.MessageRequestDeclined, new { npc = npcName, item = itemName }), 4500f));
            return;
        }
        // The host already counted the hand-in; friendship follows only if the candy is still here to give.
        bool handedOver = ConsumeInventoryItem(Game1.player, message.ItemId);
        if (npc != null && handedOver)
        {
            Game1.player.changeFriendship(CandyHuntRules.RequestFriendship, npc);
            npc.doEmote(Character.happyEmote);
        }
        Game1.playSound("coin");
        Game1.addHUDMessage(NoIconMessage(mod.T(CandyHuntText.MessageRequestDone, new
        {
            npc = npcName,
            item = itemName,
            bonus = CandyHuntRules.RequestBonus,
            score = message.Score,
        }), 4500f));
        if (npc != null)
            Game1.DrawDialogue(new Dialogue(npc, null, mod.T(CandyHuntText.DialogueRequestThanks, new { item = itemName })));
    }

    private void HandleStateMessage(CandyStateMessage message)
    {
        _session.ApplyRemote(
            message.Active,
            message.Collected,
            message.Goal,
            message.TotalSeconds,
            message.RemainingSeconds,
            message.Score,
            message.Stage,
            message.FinaleTotalSeconds,
            message.FinaleRemainingSeconds,
            message.Requests);
        // The host may play in another language. Resolve names once per update, outside the HUD draw loop.
        foreach (CandyRequest request in _session.Requests)
        {
            if (Game1.getCharacterFromName(request.NpcName) is NPC npc)
                request.NpcDisplayName = npc.displayName;
        }
        if (!message.Active)
        {
            _pendingPickup = null;
            _remoteFinaleTile = null;
        }
        else if (message.FinaleX >= 0 && message.FinaleY >= 0)
        {
            _remoteFinaleTile = new Vector2(message.FinaleX, message.FinaleY);
        }
        else
        {
            _remoteFinaleTile = null;
        }
    }

    private void HandleCollectedMessage(CandyCollectedMessage message)
    {
        if (Game1.player == null)
            return;
        string itemName = ItemName(message.ItemId);
        if (message.Cursed || message.ItemId == CandyHuntRules.CursedCandyItemId)
        {
            ApplyCurse(message.CurseSeconds);
            Game1.playSound("cancel");
            Game1.addHUDMessage(NoIconMessage(FormatCursedMessage(CandyHuntRules.CursedPenalty, message.CurseSeconds, message.Score), 5000f));
            return;
        }
        if (string.IsNullOrWhiteSpace(message.ItemId))
            return;
        Item? item = ItemRegistry.Create(message.ItemId, 1, 0, allowNull: true);
        if (item == null)
            return;
        bool added = Game1.player.addItemToInventoryBool(item);
        if (!added)
            Game1.createItemDebris(item, Game1.player.Position, Game1.player.FacingDirection, Game1.currentLocation);
        Game1.playSound("coin");
        Game1.addHUDMessage(NoIconMessage(FormatCollectMessage(itemName, message.Collected, message.Goal, message.Score), 3500f));
    }

    private void HandleEndedMessage(CandyEndedMessage message)
    {
        _session.Reset();
        _pendingPickup = null;
        _remoteFinaleTile = null;
        ClearCurse();
        switch (message.Kind)
        {
            case CandyEndKinds.Win:
            {
                CandyTier tier = Enum.TryParse(message.Tier, out CandyTier parsed) ? parsed : CandyTier.Trickster;
                string prizeDescription = "";
                if (InTown(Game1.currentLocation))
                {
                    CandyPrize prize = new(tier, message.PrizeItemId, message.PrizeAmount, message.BonusItemId, message.BonusItemAmount, message.PrizeGold);
                    prizeDescription = AwardPrize(prize, CandyHuntRules.PaysPrizeGold(isHost: false, message.SharedWallet));
                }
                Game1.addHUDMessage(NoIconMessage(FormatWinMessage(prizeDescription, tier, message.Score, message.FoundFinale, message.FinaleMissed), 7000f));
                Game1.playSound("achievement");
                break;
            }
            case CandyEndKinds.Lose:
                Game1.addHUDMessage(NoIconMessage(FormatLoseMessage(message.Collected, message.Goal, message.Score), 6000f));
                Game1.playSound("cancel");
                break;
            case CandyEndKinds.LeftTown:
                Game1.addHUDMessage(NoIconMessage(mod.T(CandyHuntText.MessageHostLeftTown), 4500f));
                break;
        }
    }

    private static bool BeforeNpcCheckAction(NPC __instance, Farmer who, ref bool __result)
    {
        return instance is null || instance.HandleNpcInteraction(__instance, who, ref __result);
    }

    private bool HandleNpcInteraction(NPC npc, Farmer who, ref bool __result)
    {
        if (!Config.Enabled || !_session.Active || _session.Stage != CandyHuntStages.Candy || who != Game1.player || Game1.player == null)
            return true;
        if (!InTown(Game1.currentLocation))
            return true;
        int index = -1;
        for (int i = 0; i < _session.Requests.Count; i++)
        {
            if (string.Equals(_session.Requests[i].NpcName, npc.Name, StringComparison.Ordinal))
            {
                index = i;
                break;
            }
        }
        if (index < 0 || _session.Requests[index].Fulfilled)
            return true;
        CandyRequest request = _session.Requests[index];
        string itemName = ItemName(request.ItemId);
        if (!HasInventoryItem(who, request.ItemId))
        {
            Game1.DrawDialogue(new Dialogue(npc, null, mod.T(CandyHuntText.DialogueRequest, new { item = itemName })));
            __result = true;
            return false;
        }
        if (!Context.IsMainPlayer)
        {
            SendMessage(new CandyHandInMessage
            {
                NpcName = request.NpcName,
                ItemId = request.ItemId,
            }, CandyMessageTypes.Request, Game1.MasterPlayer.UniqueMultiplayerID);
            __result = true;
            return false;
        }
        ConsumeInventoryItem(who, request.ItemId);
        if (_session.CompleteRequest(request.NpcName, CandyHuntRules.RequestBonus))
        {
            who.changeFriendship(CandyHuntRules.RequestFriendship, npc);
            BroadcastState();
            npc.doEmote(Character.happyEmote);
            Game1.playSound("coin");
            Game1.addHUDMessage(NoIconMessage(mod.T(CandyHuntText.MessageRequestDone, new
            {
                npc = request.NpcDisplayName,
                item = itemName,
                bonus = CandyHuntRules.RequestBonus,
                score = _session.Score,
            }), 4500f));
            mod.Monitor.Log($"Delivered {itemName} to {request.NpcDisplayName}; score {_session.Score}.", LogLevel.Info);
        }
        Game1.DrawDialogue(new Dialogue(npc, null, mod.T(CandyHuntText.DialogueRequestThanks, new { item = itemName })));
        __result = true;
        return false;
    }

    private static bool HasInventoryItem(Farmer player, string itemId)
    {
        foreach (Item? item in player.Items)
        {
            if (item != null && item.QualifiedItemId == itemId && item.Stack > 0)
                return true;
        }
        return false;
    }

    private static bool ConsumeInventoryItem(Farmer player, string itemId)
    {
        for (int i = 0; i < player.Items.Count; i++)
        {
            Item? item = player.Items[i];
            if (item == null || item.QualifiedItemId != itemId || item.Stack <= 0)
                continue;
            item.Stack -= 1;
            if (item.Stack <= 0)
                player.Items[i] = null;
            return true;
        }
        return false;
    }

    private bool RequireHost()
    {
        if (!Config.Enabled)
        {
            mod.Monitor.Log(mod.T("feature.disabled", new { feature = mod.T("feature.candyhunt") }), LogLevel.Warn);
            return false;
        }
        if (Context.IsMainPlayer)
            return true;
        mod.Monitor.Log(mod.T(CandyHuntText.ConsoleHostOnly), LogLevel.Warn);
        return false;
    }

    private void CommandStart()
    {
        if (!RequireHost())
            return;
        if (!Context.IsWorldReady || Game1.player == null)
        {
            mod.Monitor.Log(mod.T(CandyHuntText.ConsoleNeedSave), LogLevel.Warn);
            return;
        }
        if (_session.Active)
        {
            mod.Monitor.Log(mod.T(CandyHuntText.ConsoleAlreadyActive), LogLevel.Info);
            return;
        }
        if (!InTown(Game1.currentLocation))
        {
            mod.Monitor.Log(mod.T(CandyHuntText.ConsoleTravelToTown), LogLevel.Warn);
            return;
        }
        StartHunt(Game1.currentLocation);
    }

    private void CommandStop()
    {
        if (!RequireHost())
            return;
        if (!_session.Active)
        {
            mod.Monitor.Log(mod.T(CandyHuntText.ConsoleNotActive), LogLevel.Info);
            return;
        }
        CancelHunt(notify: false);
        mod.Monitor.Log(mod.T(CandyHuntText.ConsoleStopped), LogLevel.Info);
    }

    private void CommandReset()
    {
        if (!RequireHost())
            return;
        if (!Context.IsWorldReady || Game1.player == null)
        {
            mod.Monitor.Log(mod.T(CandyHuntText.ConsoleNeedSave), LogLevel.Warn);
            return;
        }
        if (_session.Active)
            CancelHunt(notify: false);
        Game1.player.modData.Remove(CandyHuntRules.PlayedDateKey);
        mod.Monitor.Log(mod.T(CandyHuntText.ConsoleReset), LogLevel.Info);
    }
}
