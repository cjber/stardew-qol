using System.Collections.Generic;
using System.Linq;

namespace StardewQol.Core;

/// <summary>Message types sent between the host and farmhands.</summary>
public static class CandyMessageTypes
{
    public const string State = "candy.state";
    public const string Pickup = "candy.pickup";
    public const string Collected = "candy.collected";
    public const string Request = "candy.request";
    public const string RequestResult = "candy.requestResult";
    public const string Ended = "candy.ended";
}

/// <summary>Hunt progress broadcast by the host.</summary>
public sealed class CandyStateMessage
{
    public bool Active { get; set; }
    public string Stage { get; set; } = CandyHuntStages.None;
    public int Collected { get; set; }
    public int Goal { get; set; }
    public int Score { get; set; }
    public int TotalSeconds { get; set; }
    public int RemainingSeconds { get; set; }
    public int FinaleTotalSeconds { get; set; }
    public int FinaleRemainingSeconds { get; set; }
    public int FinaleX { get; set; } = -1;
    public int FinaleY { get; set; } = -1;
    public List<CandyRequest> Requests { get; set; } = new();

    public static CandyStateMessage From(CandyHuntSession session, CandyTile? finaleTile = null)
    {
        return new CandyStateMessage
        {
            Active = session.Active,
            Stage = session.Stage,
            Collected = session.Collected,
            Goal = session.Goal,
            Score = session.Score,
            TotalSeconds = session.TotalSeconds,
            RemainingSeconds = session.RemainingSeconds,
            FinaleTotalSeconds = session.FinaleTotalSeconds,
            FinaleRemainingSeconds = session.FinaleRemainingSeconds,
            FinaleX = finaleTile?.X ?? -1,
            FinaleY = finaleTile?.Y ?? -1,
            Requests = session.Requests.Select(request => request.Clone()).ToList(),
        };
    }
}

/// <summary>A farmhand asks the host to collect the candy on a tile.</summary>
public sealed class CandyPickupMessage
{
    public int X { get; set; }
    public int Y { get; set; }
}

/// <summary>The host tells a farmhand which candy it collected.</summary>
public sealed class CandyCollectedMessage
{
    public string ItemId { get; set; } = "";
    public int Collected { get; set; }
    public int Goal { get; set; }
    public int Score { get; set; }
    public bool Cursed { get; set; }
    public int CurseSeconds { get; set; }
}

/// <summary>A farmhand asks the host to accept a candy handed to a villager. The farmhand keeps the candy until the host answers.</summary>
public sealed class CandyHandInMessage
{
    public string NpcName { get; set; } = "";
    public string ItemId { get; set; } = "";
}

/// <summary>The host's answer to a hand-in. The farmhand gives up the candy only when it was accepted.</summary>
public sealed class CandyHandInResultMessage
{
    public string NpcName { get; set; } = "";
    public string ItemId { get; set; } = "";
    public bool Accepted { get; set; }
    public int Score { get; set; }
}

/// <summary>Reasons the host can end a hunt.</summary>
public static class CandyEndKinds
{
    public const string Win = "win";
    public const string Lose = "lose";
    public const string LeftTown = "left";
    public const string Stop = "stop";
}

/// <summary>The host announces the end of a hunt and its prize values.</summary>
public sealed class CandyEndedMessage
{
    public string Kind { get; set; } = "";
    public int Collected { get; set; }
    public int Goal { get; set; }
    public int Score { get; set; }
    public string Tier { get; set; } = "";
    public string PrizeItemId { get; set; } = "";
    public int PrizeAmount { get; set; }
    public string BonusItemId { get; set; } = "";
    public int BonusItemAmount { get; set; }
    public int PrizeGold { get; set; }
    public bool SharedWallet { get; set; }
    public bool FoundFinale { get; set; }
    public bool FinaleMissed { get; set; }
}
