using System;
using System.Collections.Generic;
using System.Linq;

namespace StardewQol.Core;

/// <summary>A tile coordinate in a Stardew Valley map.</summary>
public readonly record struct CandyTile(int X, int Y);

/// <summary>A rectangular group of tiles on a map.</summary>
public readonly record struct CandyArea(int X, int Y, int Width, int Height)
{
    public bool Contains(int x, int y) => x >= X && x < X + Width && y >= Y && y < Y + Height;

    public bool Contains(CandyTile spot) => Contains(spot.X, spot.Y);
}

/// <summary>The prize tier reached by a hunt score.</summary>
public enum CandyTier
{
    Trickster,
    Prankster,
    SpiritsFavourite,
}

/// <summary>Prize awarded at the end of a hunt.</summary>
public sealed record CandyPrize(
    CandyTier Tier,
    string ItemId,
    int ItemAmount,
    string BonusItemId,
    int BonusItemAmount,
    int Gold);

/// <summary>A villager in town who can ask for a specific candy.</summary>
public sealed class CandyRequest
{
    public string NpcName { get; set; } = "";
    public string NpcDisplayName { get; set; } = "";
    public string ItemId { get; set; } = "";
    public bool Fulfilled { get; set; }

    public CandyRequest Clone()
    {
        return new CandyRequest
        {
            NpcName = NpcName,
            NpcDisplayName = NpcDisplayName,
            ItemId = ItemId,
            Fulfilled = Fulfilled,
        };
    }
}

/// <summary>A villager who is in town when a hunt starts.</summary>
public sealed record CandyVillager(string Name, string DisplayName);

/// <summary>Game-independent rules for the Trick-or-Treat Candy Hunt.</summary>
public static class CandyHuntRules
{
    public const string CandyMarkerKey = "cjber.StardewQol/CandyHunt/candy";
    public const string FinaleMarkerKey = "cjber.StardewQol/CandyHunt/finale";
    public const string PlayedDateKey = "cjber.StardewQol/CandyHunt/playedDate";

    // The Cursed Candy keeps the ID it had as a standalone mod so saves that hold one still load.
    public const string CursedCandyId = "cjber.TrickOrTreatCandyHunt_CursedCandy";
    public const string CursedCandyItemId = "(O)" + CursedCandyId;
    public const string CursedCandyTexture = "Mods/cjber.TrickOrTreatCandyHunt/CursedCandy";
    public const string CursedBuffId = "cjber.TrickOrTreatCandyHunt_Cursed";
    public const string FinaleItemId = "(O)373";
    public const int RequestFriendship = 50;

    public const string HuntSeason = "Fall";
    // The normal town is closed on Fall 27 for Spirit's Eve, so the hunt runs the day before.
    public const int HuntDay = 26;
    public const int StartTime = 900;
    public const int EndTime = 2300;

    public const int MinHuntSeconds = 15;
    public const int MaxHuntSeconds = 900;
    public const int MinCandyGoal = 1;
    public const int MaxCandyGoal = 20;

    public const int CandyCount = 10;
    public const int CursedCandyCount = 2;
    public const int RequestCount = 3;
    public const int CurseSeconds = 12;
    public const int ScorePerCandy = 10;
    public const int RequestBonus = 50;
    public const int CursedPenalty = 20;
    public const int TimeBonusPerSecond = 1;
    public const int TierTwoScore = 140;
    public const int TierThreeScore = 210;
    public const int TierTwoGold = 150;
    public const int TierThreeGold = 400;
    public const string TopTierItemId = "(O)279";
    public const int TopTierAmount = 1;
    public const string PrizeItemId = "(O)373";
    public const int PrizeAmount = 1;
    public const int PrizeGold = 250;
    public const int FinaleSeconds = 45;
    public const int FinaleBonus = 80;
    public const int FinaleMinDistance = 12;

    /// <summary>Existing sweet items from Data/Objects used as hunt candy.</summary>
    public static readonly string[] CandyItemIds =
    {
        "(O)612", // Cranberry Candy
        "(O)220", // Chocolate Cake
        "(O)223", // Cookie
        "(O)221", // Pink Cake
        "(O)608", // Pumpkin Pie
        "(O)731", // Maple Bar
        "(O)604", // Plum Pudding
        "(O)243", // Miner's Treat
    };

    /// <summary>Town areas where candies can be hidden. Walkable tiles inside them are picked at random.</summary>
    public static readonly CandyArea[] HideAreas =
    {
        new(20, 54, 34, 12),  // north approach and town square
        new(16, 57, 56, 24),  // town centre and paths
        new(56, 72, 20, 18),  // bridge, riverbank and graveyard
        new(78, 72, 20, 20),  // east path and hillside
        new(40, 90, 36, 10),  // southern path
    };

    public static int NormalizeHuntSeconds(int seconds) => Math.Clamp(seconds, MinHuntSeconds, MaxHuntSeconds);

    public static int NormalizeCandyGoal(int goal) => Math.Clamp(goal, MinCandyGoal, MaxCandyGoal);

    /// <summary>How many candies are hidden: the usual number, or enough to reach a higher goal.</summary>
    public static int HiddenCandyCount(int goal) => Math.Max(CandyCount, goal);

    public static bool IsHuntDay(string? season, int day)
    {
        return string.Equals(season, HuntSeason, StringComparison.OrdinalIgnoreCase) && day == HuntDay;
    }

    public static bool IsWithinHuntTime(int timeOfDay)
    {
        return timeOfDay >= StartTime && timeOfDay < EndTime;
    }

    public static string DateKey(string? season, int day, int year)
    {
        return $"{(season ?? "").ToLowerInvariant()} {day} {year}";
    }

    public static bool IsPlayedToday(string? storedDateKey, string? season, int day, int year)
    {
        return string.Equals(storedDateKey, DateKey(season, day, year), StringComparison.Ordinal);
    }

    public static bool CanStartToday(string? season, int day, int year, int timeOfDay, string? storedDateKey, bool inTown, bool festivalActive)
    {
        return inTown
            && !festivalActive
            && IsHuntDay(season, day)
            && IsWithinHuntTime(timeOfDay)
            && !IsPlayedToday(storedDateKey, season, day, year);
    }

    public static int RemainingSeconds(double elapsedSeconds, int totalSeconds)
    {
        double remaining = totalSeconds - Math.Max(0, elapsedSeconds);
        if (remaining <= 0)
            return 0;
        return (int)Math.Ceiling(remaining);
    }

    public static string FormatTime(int seconds)
    {
        int clamped = Math.Max(0, seconds);
        return $"{clamped / 60}:{clamped % 60:D2}";
    }

    public static string FormatClock(int time)
    {
        int hours = time / 100;
        int minutes = time % 100;
        string suffix = hours >= 12 && hours < 24 ? "PM" : "AM";
        int displayHours = hours % 12;
        if (displayHours == 0)
            displayHours = 12;
        return $"{displayHours}:{minutes:D2} {suffix}";
    }

    /// <summary>Walkable tiles reachable from start within bounds in four directions.</summary>
    public static HashSet<CandyTile> ReachableTiles(CandyTile start, CandyArea bounds, Func<CandyTile, bool> isWalkable)
    {
        HashSet<CandyTile> reachable = new();
        if (!bounds.Contains(start))
            return reachable;
        Queue<CandyTile> queue = new();
        reachable.Add(start);
        queue.Enqueue(start);
        CandyTile[] steps =
        {
            new(1, 0),
            new(-1, 0),
            new(0, 1),
            new(0, -1),
        };
        while (queue.Count > 0)
        {
            CandyTile current = queue.Dequeue();
            foreach (CandyTile step in steps)
            {
                CandyTile next = new(current.X + step.X, current.Y + step.Y);
                if (!bounds.Contains(next) || reachable.Contains(next) || !isWalkable(next))
                    continue;
                reachable.Add(next);
                queue.Enqueue(next);
            }
        }
        return reachable;
    }

    public static bool IsWithinPickupRange(int playerX, int playerY, int candyX, int candyY)
    {
        return Math.Abs(playerX - candyX) <= 1 && Math.Abs(playerY - candyY) <= 1;
    }

    public static bool HasWon(int collected, int goal)
    {
        return collected >= goal;
    }

    public static CandyTier TierForScore(int score)
    {
        if (score >= TierThreeScore)
            return CandyTier.SpiritsFavourite;
        if (score >= TierTwoScore)
            return CandyTier.Prankster;
        return CandyTier.Trickster;
    }

    public static CandyPrize PrizeFor(CandyTier tier)
    {
        int gold = PrizeGold;
        string bonusItemId = "";
        int bonusItemAmount = 0;
        if (tier == CandyTier.Prankster)
        {
            gold += TierTwoGold;
        }
        else if (tier == CandyTier.SpiritsFavourite)
        {
            gold += TierThreeGold;
            bonusItemId = TopTierItemId;
            bonusItemAmount = TopTierAmount;
        }
        return new CandyPrize(tier, PrizeItemId, PrizeAmount, bonusItemId, bonusItemAmount, gold);
    }

    /// <summary>
    /// Whether this player's copy of the prize pays the gold. With separate wallets every player is paid
    /// into their own wallet; with a shared wallet only the host pays, so the team is paid once.
    /// </summary>
    public static bool PaysPrizeGold(bool isHost, bool sharedWallet)
    {
        return isHost || !sharedWallet;
    }

    /// <summary>Direction from one tile to another, using map coordinates where y grows south.</summary>
    public static string CompassDirection(int fromX, int fromY, int toX, int toY)
    {
        int dx = toX - fromX;
        int dy = toY - fromY;
        if (Math.Abs(dx) <= 1 && Math.Abs(dy) <= 1)
            return "here";
        bool east = dx > 1;
        bool west = dx < -1;
        bool south = dy > 1;
        bool north = dy < -1;
        if (north && east)
            return "north-east";
        if (north && west)
            return "north-west";
        if (south && east)
            return "south-east";
        if (south && west)
            return "south-west";
        if (north)
            return "north";
        if (south)
            return "south";
        return east ? "east" : "west";
    }

    /// <summary>Pick a finale tile far from the player, falling back to the farthest candidate.</summary>
    public static CandyTile? PickFinaleSpot(IReadOnlyList<CandyTile> candidates, int playerX, int playerY, int minDistance, Random rng)
    {
        if (candidates.Count == 0)
            return null;
        List<CandyTile> far = candidates
            .Where(spot => Math.Abs(spot.X - playerX) + Math.Abs(spot.Y - playerY) >= minDistance)
            .ToList();
        if (far.Count == 0)
        {
            int best = candidates.Max(spot => Math.Abs(spot.X - playerX) + Math.Abs(spot.Y - playerY));
            far = candidates
                .Where(spot => Math.Abs(spot.X - playerX) + Math.Abs(spot.Y - playerY) == best)
                .ToList();
        }
        return far[rng.Next(far.Count)];
    }

    public static IReadOnlyList<CandyTile> PickSpots(IEnumerable<CandyTile> candidates, int count, Random rng)
    {
        if (count <= 0)
            return Array.Empty<CandyTile>();
        List<CandyTile> pool = candidates.Distinct().ToList();
        Shuffle(pool, rng);
        return pool.Take(Math.Min(count, pool.Count)).ToArray();
    }

    public static IReadOnlyList<string> PickCandyIds(int count, Random rng)
    {
        if (count <= 0)
            return Array.Empty<string>();
        List<string> bag = new();
        while (bag.Count < count)
        {
            List<string> batch = CandyItemIds.ToList();
            Shuffle(batch, rng);
            bag.AddRange(batch);
        }
        return bag.Take(count).ToArray();
    }

    /// <summary>Build a hunt bag of sweet candies and cursed candies in random order.</summary>
    public static IReadOnlyList<string> PickHuntCandyIds(int sweetCount, int cursedCount, Random rng)
    {
        sweetCount = Math.Max(0, sweetCount);
        cursedCount = Math.Max(0, cursedCount);
        if (sweetCount + cursedCount == 0)
            return Array.Empty<string>();
        List<string> bag = PickCandyIds(sweetCount, rng).ToList();
        for (int i = 0; i < cursedCount; i++)
            bag.Add(CursedCandyItemId);
        Shuffle(bag, rng);
        return bag;
    }

    /// <summary>Pick distinct villagers with distinct candy wishes from the candies hidden in town.</summary>
    public static IReadOnlyList<CandyRequest> PickRequests(
        IReadOnlyList<CandyVillager> villagers,
        int count,
        IEnumerable<string> availableCandyIds,
        Random rng)
    {
        if (count <= 0 || villagers.Count == 0)
            return Array.Empty<CandyRequest>();
        List<CandyVillager> people = villagers
            .Where(candidate => !string.IsNullOrWhiteSpace(candidate.Name))
            .GroupBy(candidate => candidate.Name, StringComparer.Ordinal)
            .Select(group => group.First())
            .ToList();
        List<string> candies = availableCandyIds
            .Where(id => !string.IsNullOrWhiteSpace(id) && id != CursedCandyItemId)
            .Distinct(StringComparer.Ordinal)
            .ToList();
        Shuffle(people, rng);
        Shuffle(candies, rng);
        int total = Math.Min(count, Math.Min(people.Count, candies.Count));
        List<CandyRequest> requests = new();
        for (int i = 0; i < total; i++)
        {
            requests.Add(new CandyRequest
            {
                NpcName = people[i].Name,
                NpcDisplayName = people[i].DisplayName,
                ItemId = candies[i],
            });
        }
        return requests;
    }

    private static void Shuffle<T>(IList<T> list, Random rng)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = rng.Next(i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
    }
}
