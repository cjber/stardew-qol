using System.Collections.Generic;
using System.Linq;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewQol.Core;
using StardewValley;
using StardewValley.Objects;
using StardewValley.TerrainFeatures;

namespace StardewQol;

/// <summary>What the farm briefing page lists, read from the game once when it opens.</summary>
internal sealed record BriefingFacts(
    string WeatherToday,
    string WeatherTomorrow,
    IReadOnlyList<BirthdayEntry> Birthdays,
    IReadOnlyList<FestivalEntry> Festivals,
    int CropsRipe,
    int CropsWithering,
    int CropsToWater,
    int MachinesReady,
    IReadOnlyList<(Reminder Reminder, GameDate Next)> Reminders);

/// <summary>The farm briefing page: today's weather, birthdays and festivals, what the farm needs and the next reminders.</summary>
internal sealed class BriefingFeature
{
    private readonly ModEntry mod;
    private bool openPending;

    public BriefingFeature(ModEntry mod)
    {
        this.mod = mod;
    }

    private BriefingConfig Config => mod.Config.Briefing;

    internal void RegisterEvents()
    {
        var helper = mod.Helper;
        helper.Events.GameLoop.DayStarted += (_, _) => openPending = Config.Enabled && Config.OpenEachMorning;
        helper.Events.GameLoop.ReturnedToTitle += (_, _) => openPending = false;
        helper.Events.GameLoop.UpdateTicked += OnUpdateTicked;
        helper.Events.Input.ButtonsChanged += OnButtonsChanged;
        helper.ConsoleCommands.Add("briefing", mod.T("briefing.command.description"), (_, _) => OpenMenu());
    }

    internal void OnEnabledChanged()
    {
        if (!Config.Enabled)
            openPending = false;
    }

    private void OnUpdateTicked(object? sender, UpdateTickedEventArgs e)
    {
        if (!openPending || !Context.IsPlayerFree || Game1.activeClickableMenu is not null || Game1.dialogueUp)
            return;
        openPending = false;
        OpenMenu();
    }

    private void OnButtonsChanged(object? sender, ButtonsChangedEventArgs e)
    {
        if (Config.Enabled && Context.IsPlayerFree && Config.OpenKey.JustPressed())
            OpenMenu();
    }

    internal void OpenMenu()
    {
        if (!Config.Enabled)
        {
            mod.Monitor.Log(mod.T("feature.disabled", new { feature = mod.T(BriefingText.FeatureName) }), LogLevel.Warn);
            return;
        }
        if (!Context.IsWorldReady)
        {
            mod.Monitor.Log(mod.T("log.load_save_first"), LogLevel.Warn);
            return;
        }
        Game1.activeClickableMenu = new BriefingMenu(mod, Gather());
    }

    private BriefingFacts Gather()
    {
        GameDate today = ModEntry.Today;
        string contextId = Game1.currentLocation?.GetLocationContextId() ?? "Default";
        var weather = Game1.netWorldState.Value.GetWeatherForLocation(contextId);

        var villagers = Utility.getAllCharacters()
            .Where(npc => npc.CanSocialize && Game1.player.friendshipData.ContainsKey(npc.Name) && !string.IsNullOrEmpty(npc.Birthday_Season))
            .Select(npc => (npc.displayName, GameDate.ParseSeason(npc.Birthday_Season), npc.Birthday_Day))
            .DistinctBy(v => v.displayName);
        var festivalDates = Game1.content.Load<Dictionary<string, string>>("Data\\Festivals\\FestivalDates");

        int ripe = 0, withering = 0, thirsty = 0, machines = 0;
        int nextSeason = (today.SeasonIndex + 1) % 4;
        Utility.ForEachLocation(location =>
        {
            bool ignoresSeasons = location.SeedsIgnoreSeasonsHere();
            var dirts = location.terrainFeatures.Values.OfType<HoeDirt>()
                .Concat(location.objects.Values.OfType<IndoorPot>().Select(pot => pot.hoeDirt.Value));
            foreach (HoeDirt dirt in dirts)
            {
                if (dirt.crop is not { } crop || crop.dead.Value || crop.forageCrop.Value)
                    continue;
                bool isRipe = dirt.readyForHarvest();
                var data = crop.GetData();
                bool growsNext = ignoresSeasons || (data?.Seasons.Contains((Season)nextSeason) ?? false);
                int days = crop.fullyGrown.Value
                    ? crop.dayOfCurrentPhase.Value
                    : BriefingRules.DaysToRipe(crop.phaseDays.ToList(), crop.currentPhase.Value, crop.dayOfCurrentPhase.Value);
                switch (BriefingRules.Outlook(new CropFacts(isRipe, days, growsNext), today))
                {
                    case CropOutlook.Ripe: ripe++; break;
                    case CropOutlook.WithersUnripe: withering++; break;
                }
                if (!isRipe && (data?.NeedsWatering ?? true) && dirt.state.Value == HoeDirt.dry)
                    thirsty++;
            }
            foreach (StardewValley.Object obj in location.objects.Values)
            {
                if (obj.readyForHarvest.Value && obj.heldObject.Value is not null)
                    machines++;
            }
            return true;
        });

        return new BriefingFacts(
            weather.Weather,
            weather.WeatherForTomorrow,
            BriefingRules.UpcomingBirthdays(villagers, today),
            BriefingRules.UpcomingFestivals(festivalDates, today),
            ripe, withering, thirsty, machines,
            mod.Reminders.LoadBook().Upcoming(today));
    }
}
