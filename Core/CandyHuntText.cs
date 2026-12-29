using System.Collections.Generic;

namespace StardewQol.Core;

/// <summary>Translation keys for every player-facing message and setting label of the Candy Hunt.</summary>
public static class CandyHuntText
{
    public const string HudTitle = "candy.hud.title";
    public const string HudStats = "candy.hud.stats";
    public const string HudFinaleTitle = "candy.hud.finale_title";
    public const string HudFinaleStats = "candy.hud.finale_stats";
    public const string HudRequests = "candy.hud.requests";
    public const string HudRequestItem = "candy.hud.request_item";
    public const string HudDone = "candy.hud.done";
    public const string HudHint = "candy.hud.hint";
    public const string HudCursed = "candy.hud.cursed";
    public const string MessageDay = "candy.message.day";
    public const string MessageStart = "candy.message.start";
    public const string MessageCollect = "candy.message.collect";
    public const string MessageCursed = "candy.message.cursed";
    public const string MessageRequestDeclined = "candy.message.request_declined";
    public const string MessageRequestDone = "candy.message.request_done";
    public const string MessageWin = "candy.message.win";
    public const string MessageWinNoPrize = "candy.message.win_no_prize";
    public const string MessageWinFinale = "candy.message.win_finale";
    public const string MessageWinFinaleNoPrize = "candy.message.win_finale_no_prize";
    public const string MessageWinFinaleMissed = "candy.message.win_finale_missed";
    public const string MessageWinFinaleMissedNoPrize = "candy.message.win_finale_missed_no_prize";
    public const string MessageLose = "candy.message.lose";
    public const string MessageLeftTown = "candy.message.left_town";
    public const string MessageHostLeftTown = "candy.message.host_left_town";
    public const string MessageFinale = "candy.message.finale";
    public const string DialogueRequest = "candy.dialogue.request";
    public const string DialogueRequestThanks = "candy.dialogue.request_thanks";
    public const string PrizeItemCount = "candy.prize.item_count";
    public const string PrizeGold = "candy.prize.gold";
    public const string PrizeAnd = "candy.prize.and";
    public const string TierTrickster = "candy.tier.trickster";
    public const string TierPrankster = "candy.tier.prankster";
    public const string TierFavourite = "candy.tier.favourite";
    public const string ItemCursedName = "candy.item.cursed_name";
    public const string ItemCursedDescription = "candy.item.cursed_description";
    public const string BuffCursedName = "candy.buff.cursed_name";
    public const string BuffCursedDescription = "candy.buff.cursed_description";
    public const string DirectionHere = "candy.direction.here";
    public const string DirectionNorth = "candy.direction.north";
    public const string DirectionSouth = "candy.direction.south";
    public const string DirectionEast = "candy.direction.east";
    public const string DirectionWest = "candy.direction.west";
    public const string DirectionNorthEast = "candy.direction.north_east";
    public const string DirectionNorthWest = "candy.direction.north_west";
    public const string DirectionSouthEast = "candy.direction.south_east";
    public const string DirectionSouthWest = "candy.direction.south_west";
    public const string CommandStartDescription = "candy.command.start.description";
    public const string CommandStopDescription = "candy.command.stop.description";
    public const string CommandResetDescription = "candy.command.reset.description";
    public const string ConsoleTooFewSpots = "candy.console.too_few_spots";
    public const string ConsoleTooFewCandies = "candy.console.too_few_candies";
    public const string ConsoleNeedSave = "candy.console.need_save";
    public const string ConsoleHostOnly = "candy.console.host_only";
    public const string ConsoleTravelToTown = "candy.console.travel_to_town";
    public const string ConsoleAlreadyActive = "candy.console.already_active";
    public const string ConsoleNotActive = "candy.console.not_active";
    public const string ConsoleStopped = "candy.console.stopped";
    public const string ConsoleReset = "candy.console.reset";
    public const string GmcmHuntSecondsName = "candy.gmcm.hunt-seconds.name";
    public const string GmcmHuntSecondsTooltip = "candy.gmcm.hunt-seconds.tooltip";
    public const string GmcmGoalName = "candy.gmcm.goal.name";
    public const string GmcmGoalTooltip = "candy.gmcm.goal.tooltip";

    public static IReadOnlyList<string> TranslationKeys { get; } = new[]
    {
        HudTitle,
        HudStats,
        HudFinaleTitle,
        HudFinaleStats,
        HudRequests,
        HudRequestItem,
        HudDone,
        HudHint,
        HudCursed,
        MessageDay,
        MessageStart,
        MessageCollect,
        MessageCursed,
        MessageRequestDeclined,
        MessageRequestDone,
        MessageWin,
        MessageWinNoPrize,
        MessageWinFinale,
        MessageWinFinaleNoPrize,
        MessageWinFinaleMissed,
        MessageWinFinaleMissedNoPrize,
        MessageLose,
        MessageLeftTown,
        MessageHostLeftTown,
        MessageFinale,
        DialogueRequest,
        DialogueRequestThanks,
        PrizeItemCount,
        PrizeGold,
        PrizeAnd,
        TierTrickster,
        TierPrankster,
        TierFavourite,
        ItemCursedName,
        ItemCursedDescription,
        BuffCursedName,
        BuffCursedDescription,
        DirectionHere,
        DirectionNorth,
        DirectionSouth,
        DirectionEast,
        DirectionWest,
        DirectionNorthEast,
        DirectionNorthWest,
        DirectionSouthEast,
        DirectionSouthWest,
        CommandStartDescription,
        CommandStopDescription,
        CommandResetDescription,
        ConsoleTooFewSpots,
        ConsoleTooFewCandies,
        ConsoleNeedSave,
        ConsoleHostOnly,
        ConsoleTravelToTown,
        ConsoleAlreadyActive,
        ConsoleNotActive,
        ConsoleStopped,
        ConsoleReset,
        GmcmHuntSecondsName,
        GmcmHuntSecondsTooltip,
        GmcmGoalName,
        GmcmGoalTooltip,
    };
}
