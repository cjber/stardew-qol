using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewQol.Core;
using StardewValley;
using StardewValley.GameData.Weddings;

namespace StardewQol;

/// <summary>Seats co-op players with the townsfolk at the altar and has them cheer after the vows.</summary>
internal sealed class WeddingGuestsFeature
{
    private readonly ModEntry mod;
    private readonly List<Farmer> cheeringActors = new();
    private bool? patchApplied;

    public WeddingGuestsFeature(ModEntry mod)
    {
        this.mod = mod;
    }

    private WeddingGuestsConfig Config => mod.Config.WeddingGuests;

    internal void RegisterEvents()
    {
        var helper = mod.Helper;
        Event.RegisterCommand(WeddingGuestScript.SeatCommand, SeatGuests);
        Event.RegisterCommand(WeddingGuestScript.CheerCommand, CheerGuests);
        helper.Events.Content.AssetRequested += OnAssetRequested;
        helper.Events.GameLoop.UpdateTicked += OnUpdateTicked;
    }

    /// <summary>Reloads the wedding scripts when the switch changes after they were first read.</summary>
    internal void OnEnabledChanged()
    {
        if (patchApplied is { } applied && applied != Config.Enabled)
            mod.Helper.GameContent.InvalidateCache("Data/Weddings");
        patchApplied = Config.Enabled;
    }

    private void OnAssetRequested(object? sender, AssetRequestedEventArgs e)
    {
        if (!Config.Enabled || !e.NameWithoutLocale.IsEquivalentTo("Data/Weddings"))
            return;

        e.Edit(asset =>
        {
            var data = asset.GetData<WeddingData>();
            foreach (string key in data.EventScript.Keys.ToList())
                data.EventScript[key] = WeddingGuestScript.Patch(data.EventScript[key]);
        }, AssetEditPriority.Late);
    }

    /// <summary>Event command: move every co-op guest to their seat, adding them to the event if the script did not.</summary>
    private void SeatGuests(Event @event, string[] args, EventContext context)
    {
        try
        {
            Farmer marrying = @event.farmer;
            long? spouse = marrying.team.GetSpouse(marrying.UniqueMultiplayerID);
            var online = Game1.getOnlineFarmers().Select(f => f.UniqueMultiplayerID);
            foreach ((long id, WeddingGuestSeat seat) in WeddingGuestSeating.Assign(online, marrying.UniqueMultiplayerID, spouse))
            {
                Farmer? actor = @event.farmerActors.FirstOrDefault(f => f.UniqueMultiplayerID == id && f != marrying);
                if (actor == null)
                {
                    Farmer? real = Game1.GetPlayer(id, onlyOnline: true);
                    if (real == null)
                        continue;
                    actor = real.CreateFakeEventFarmer();
                    actor.completelyStopAnimatingOrDoingAction();
                    actor.hidden.Value = false;
                    actor.currentLocation = Game1.currentLocation;
                    @event.farmerActors.Add(actor);
                }
                actor.setTileLocation(new Vector2(seat.X, seat.Y));
                actor.faceDirection(seat.Direction);
            }
        }
        catch (Exception ex)
        {
            mod.Monitor.Log(mod.T(WeddingGuestsText.LogSeatFailed, new { error = ex.ToString() }), LogLevel.Error);
        }
        @event.CurrentCommand++;
    }

    /// <summary>Event command: co-op guests emote and jump while the villagers celebrate.</summary>
    private void CheerGuests(Event @event, string[] args, EventContext context)
    {
        try
        {
            if (Config.Cheer)
            {
                Farmer marrying = @event.farmer;
                long? spouse = marrying.team.GetSpouse(marrying.UniqueMultiplayerID);
                foreach (Farmer actor in @event.farmerActors)
                {
                    if (actor == marrying || !WeddingGuestSeating.IsGuest(actor.UniqueMultiplayerID, marrying.UniqueMultiplayerID, spouse))
                        continue;
                    actor.doEmote(WeddingGuestScript.CheerEmote, nextEventCommand: false);
                    actor.jump();
                    if (!cheeringActors.Contains(actor))
                        cheeringActors.Add(actor);
                }
            }
        }
        catch (Exception ex)
        {
            mod.Monitor.Log(mod.T(WeddingGuestsText.LogCheerFailed, new { error = ex.ToString() }), LogLevel.Error);
        }
        @event.CurrentCommand++;
    }

    /// <summary>The game only updates the event's main farmer, so advance guest cheer animations here.</summary>
    private void OnUpdateTicked(object? sender, UpdateTickedEventArgs e)
    {
        if (cheeringActors.Count == 0)
            return;
        if (!Context.IsWorldReady || Game1.CurrentEvent is null || Game1.currentGameTime is null)
        {
            cheeringActors.Clear();
            return;
        }
        foreach (Farmer actor in cheeringActors.ToList())
        {
            actor.Update(Game1.currentGameTime, Game1.currentLocation);
            if (!actor.IsEmoting && actor.yJumpOffset == 0)
                cheeringActors.Remove(actor);
        }
    }
}
