using System;
using System.Collections.Generic;
using System.Linq;

namespace StardewQol.Core;

/// <summary>Which stage of the hunt is running.</summary>
public static class CandyHuntStages
{
    public const string None = "none";
    public const string Candy = "candy";
    public const string Finale = "finale";
}

/// <summary>State of a running hunt, shared by the host and farmhands.</summary>
public sealed class CandyHuntSession
{
    private readonly List<CandyRequest> _requests = new();

    public bool Active { get; private set; }
    public string Stage { get; private set; } = CandyHuntStages.None;
    public int Collected { get; private set; }
    public int Goal { get; private set; } = 1;
    public int TotalSeconds { get; private set; } = 1;
    public double ElapsedSeconds { get; private set; }
    public int Score { get; private set; }
    public int FinaleTotalSeconds { get; private set; } = 1;
    public double FinaleElapsedSeconds { get; private set; }
    public IReadOnlyList<CandyRequest> Requests => _requests;

    public int RemainingSeconds => CandyHuntRules.RemainingSeconds(ElapsedSeconds, TotalSeconds);
    public int FinaleRemainingSeconds => CandyHuntRules.RemainingSeconds(FinaleElapsedSeconds, FinaleTotalSeconds);

    public void Start(int goal, int totalSeconds, IReadOnlyList<CandyRequest>? requests = null)
    {
        Active = true;
        Stage = CandyHuntStages.Candy;
        Collected = 0;
        Goal = Math.Max(1, goal);
        TotalSeconds = Math.Max(1, totalSeconds);
        ElapsedSeconds = 0;
        Score = 0;
        FinaleTotalSeconds = 1;
        FinaleElapsedSeconds = 0;
        _requests.Clear();
        if (requests != null)
            _requests.AddRange(requests.Select(request => request.Clone()));
    }

    /// <summary>Advance the active stage countdown. Returns true when its time has run out.</summary>
    public bool Advance(double deltaSeconds)
    {
        if (!Active)
            return false;
        if (Stage == CandyHuntStages.Finale)
        {
            if (deltaSeconds > 0)
                FinaleElapsedSeconds += deltaSeconds;
            return FinaleRemainingSeconds <= 0;
        }
        if (deltaSeconds > 0)
            ElapsedSeconds += deltaSeconds;
        return RemainingSeconds <= 0;
    }

    /// <summary>Record one sweet candy and return the new total.</summary>
    public int Collect(int score)
    {
        if (!Active || Stage != CandyHuntStages.Candy)
            return Collected;
        Collected++;
        Score += Math.Max(0, score);
        return Collected;
    }

    /// <summary>Record one cursed candy: it costs points and does not count toward the goal.</summary>
    public void CollectCursed(int penalty)
    {
        if (!Active || Stage != CandyHuntStages.Candy)
            return;
        Score -= Math.Max(0, penalty);
    }

    /// <summary>Mark a villager request as handed in and add its score bonus. A given item must be the one the villager wished for.</summary>
    public bool CompleteRequest(string npcName, int bonus, string? itemId = null)
    {
        if (!Active || Stage != CandyHuntStages.Candy)
            return false;
        int index = _requests.FindIndex(request => string.Equals(request.NpcName, npcName, StringComparison.Ordinal));
        if (index < 0 || _requests[index].Fulfilled)
            return false;
        if (itemId != null && !string.Equals(_requests[index].ItemId, itemId, StringComparison.Ordinal))
            return false;
        _requests[index].Fulfilled = true;
        Score += Math.Max(0, bonus);
        return true;
    }

    /// <summary>Add wishes up to <paramref name="targetCount"/> without changing existing wishes or repeating villagers or candies.</summary>
    /// <remarks>When one more candy ends the stage, only carried sweets count: picking up a hidden one would leave no time to hand it in.</remarks>
    public IReadOnlyList<CandyRequest> TopUpRequests(
        IReadOnlyList<CandyVillager> villagers,
        int targetCount,
        IEnumerable<string> hiddenSweets,
        IEnumerable<string> carriedSweets,
        Random rng)
    {
        if (!Active || Stage != CandyHuntStages.Candy)
            return Array.Empty<CandyRequest>();
        HashSet<string> usedNpcs = new(_requests.Select(request => request.NpcName), StringComparer.Ordinal);
        HashSet<string> usedCandies = new(_requests.Select(request => request.ItemId), StringComparer.Ordinal);
        List<CandyVillager> remainingVillagers = villagers
            .Where(villager => !usedNpcs.Contains(villager.Name))
            .ToList();
        IEnumerable<string> remainingCandies = (Goal - Collected > 1 ? hiddenSweets.Concat(carriedSweets) : carriedSweets)
            .Where(id => !usedCandies.Contains(id));

        IReadOnlyList<CandyRequest> added = CandyHuntRules.PickRequests(remainingVillagers, targetCount - _requests.Count, remainingCandies, rng);
        _requests.AddRange(added);
        return added;
    }

    /// <summary>Add the time bonus when the candy stage ends without a finale.</summary>
    public void FinishCandyStage(int timeBonusPerSecond)
    {
        if (!Active || Stage != CandyHuntStages.Candy)
            return;
        Score += RemainingSeconds * Math.Max(0, timeBonusPerSecond);
    }

    /// <summary>End the candy stage, add its time bonus and start the finale.</summary>
    public void EnterFinale(int finaleSeconds, int timeBonusPerSecond)
    {
        if (!Active || Stage != CandyHuntStages.Candy)
            return;
        FinishCandyStage(timeBonusPerSecond);
        Stage = CandyHuntStages.Finale;
        FinaleTotalSeconds = Math.Max(1, finaleSeconds);
        FinaleElapsedSeconds = 0;
    }

    /// <summary>Add the finale bonus when the Great Pumpkin is found.</summary>
    public void AwardFinaleBonus(int bonus)
    {
        if (!Active || Stage != CandyHuntStages.Finale)
            return;
        Score += Math.Max(0, bonus);
    }

    public bool HasWon => Active && (Stage == CandyHuntStages.Finale || CandyHuntRules.HasWon(Collected, Goal));

    /// <summary>Apply a state update sent by the host.</summary>
    public void ApplyRemote(
        bool active,
        int collected,
        int goal,
        int totalSeconds,
        int remainingSeconds,
        int score = 0,
        string stage = CandyHuntStages.Candy,
        int finaleTotalSeconds = 1,
        int finaleRemainingSeconds = 0,
        IReadOnlyList<CandyRequest>? requests = null)
    {
        if (!active)
        {
            Reset();
            return;
        }
        Active = true;
        Stage = stage == CandyHuntStages.Finale ? CandyHuntStages.Finale : CandyHuntStages.Candy;
        Collected = Math.Max(0, collected);
        Goal = Math.Max(1, goal);
        TotalSeconds = Math.Max(1, totalSeconds);
        ElapsedSeconds = Math.Clamp(TotalSeconds - Math.Max(0, remainingSeconds), 0, TotalSeconds);
        Score = score;
        FinaleTotalSeconds = Math.Max(1, finaleTotalSeconds);
        FinaleElapsedSeconds = Math.Clamp(FinaleTotalSeconds - Math.Max(0, finaleRemainingSeconds), 0, FinaleTotalSeconds);
        _requests.Clear();
        if (requests != null)
            _requests.AddRange(requests.Select(request => request.Clone()));
    }

    public void Reset()
    {
        Active = false;
        Stage = CandyHuntStages.None;
        Collected = 0;
        ElapsedSeconds = 0;
        Score = 0;
        FinaleTotalSeconds = 1;
        FinaleElapsedSeconds = 0;
        _requests.Clear();
    }
}
