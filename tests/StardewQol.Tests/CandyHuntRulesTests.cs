using System;
using System.Collections.Generic;
using System.Linq;
using StardewQol.Core;
using Xunit;

public class CandyHuntRulesTests
{
    [Fact]
    public void FixedSettingsMatchTheDocumentedHunt()
    {
        Assert.Equal("Fall", CandyHuntRules.HuntSeason);
        Assert.Equal(26, CandyHuntRules.HuntDay);
        Assert.Equal(900, CandyHuntRules.StartTime);
        Assert.Equal(2300, CandyHuntRules.EndTime);
        Assert.Equal(10, CandyHuntRules.CandyCount);
        Assert.Equal(2, CandyHuntRules.CursedCandyCount);
        Assert.Equal(3, CandyHuntRules.RequestCount);
        Assert.Equal(12, CandyHuntRules.CurseSeconds);
        Assert.Equal(45, CandyHuntRules.FinaleSeconds);
        Assert.Equal(80, CandyHuntRules.FinaleBonus);
        Assert.Equal(6, ConfigDefaults.CandyHuntGoal);
        Assert.Equal(180, ConfigDefaults.CandyHuntSeconds);
        Assert.Equal("(O)cjber.TrickOrTreatCandyHunt_CursedCandy", CandyHuntRules.CursedCandyItemId);
    }

    [Fact]
    public void ConfigValuesAreClamped()
    {
        Assert.Equal(15, CandyHuntRules.NormalizeHuntSeconds(1));
        Assert.Equal(900, CandyHuntRules.NormalizeHuntSeconds(5000));
        Assert.Equal(1, CandyHuntRules.NormalizeCandyGoal(0));
        Assert.Equal(20, CandyHuntRules.NormalizeCandyGoal(99));
        Assert.Equal(10, CandyHuntRules.HiddenCandyCount(6));
        Assert.Equal(15, CandyHuntRules.HiddenCandyCount(15));
    }

    [Theory]
    [InlineData("fall", 26, true)]
    [InlineData("Fall", 26, true)]
    [InlineData("spring", 26, false)]
    [InlineData("fall", 25, false)]
    [InlineData("fall", 27, false)]
    [InlineData("winter", 26, false)]
    public void HuntDayIsFallTwentySix(string season, int day, bool expected)
    {
        Assert.Equal(expected, CandyHuntRules.IsHuntDay(season, day));
    }

    [Theory]
    [InlineData(859, false)]
    [InlineData(900, true)]
    [InlineData(1500, true)]
    [InlineData(2290, true)]
    [InlineData(2300, false)]
    public void HuntTimeWindowIsStartInclusiveEndExclusive(int time, bool expected)
    {
        Assert.Equal(expected, CandyHuntRules.IsWithinHuntTime(time));
    }

    [Fact]
    public void CanStartOnlyInTownOnEligibleDayAndTime()
    {
        string? notPlayed = null;
        Assert.True(CandyHuntRules.CanStartToday("fall", 26, 1, 1000, notPlayed, inTown: true, festivalActive: false));
        Assert.False(CandyHuntRules.CanStartToday("fall", 26, 1, 1000, notPlayed, inTown: false, festivalActive: false));
        Assert.False(CandyHuntRules.CanStartToday("fall", 26, 1, 1000, notPlayed, inTown: true, festivalActive: true));
        Assert.False(CandyHuntRules.CanStartToday("fall", 26, 1, 500, notPlayed, inTown: true, festivalActive: false));
        Assert.False(CandyHuntRules.CanStartToday("fall", 27, 1, 1000, notPlayed, inTown: true, festivalActive: false));
    }

    [Fact]
    public void HuntRunsOncePerEligibleDay()
    {
        string key = CandyHuntRules.DateKey("fall", 26, 1);
        Assert.Equal("fall 26 1", key);
        Assert.False(CandyHuntRules.CanStartToday("fall", 26, 1, 1000, key, inTown: true, festivalActive: false));
        Assert.True(CandyHuntRules.CanStartToday("fall", 26, 2, 1000, key, inTown: true, festivalActive: false));
    }

    [Theory]
    [InlineData(-20, CandyTier.Trickster)]
    [InlineData(139, CandyTier.Trickster)]
    [InlineData(140, CandyTier.Prankster)]
    [InlineData(209, CandyTier.Prankster)]
    [InlineData(210, CandyTier.SpiritsFavourite)]
    public void ScoreTiersUseTheFixedThresholds(int score, CandyTier expected)
    {
        Assert.Equal(expected, CandyHuntRules.TierForScore(score));
    }

    [Fact]
    public void PrizeForTierAddsGoldAndTopTierItem()
    {
        CandyPrize trickster = CandyHuntRules.PrizeFor(CandyTier.Trickster);
        Assert.Equal("(O)373", trickster.ItemId);
        Assert.Equal(1, trickster.ItemAmount);
        Assert.Equal("", trickster.BonusItemId);
        Assert.Equal(250, trickster.Gold);

        Assert.Equal(400, CandyHuntRules.PrizeFor(CandyTier.Prankster).Gold);

        CandyPrize favourite = CandyHuntRules.PrizeFor(CandyTier.SpiritsFavourite);
        Assert.Equal(650, favourite.Gold);
        Assert.Equal("(O)279", favourite.BonusItemId);
        Assert.Equal(1, favourite.BonusItemAmount);
    }

    [Fact]
    public void CandyItemsMatchTheDocumentedList()
    {
        Assert.Equal(
            new[] { "(O)612", "(O)220", "(O)223", "(O)221", "(O)608", "(O)731", "(O)604", "(O)243" },
            CandyHuntRules.CandyItemIds);
    }

    [Theory]
    [InlineData(40, 62)]
    [InlineData(30, 70)]
    [InlineData(60, 80)]
    [InlineData(85, 80)]
    [InlineData(55, 94)]
    public void HideAreasCoverTheTownRegions(int x, int y)
    {
        Assert.Contains(CandyHuntRules.HideAreas, area => area.Contains(x, y));
    }

    [Theory]
    [InlineData(900, "9:00 AM")]
    [InlineData(1200, "12:00 PM")]
    [InlineData(1350, "1:50 PM")]
    [InlineData(2300, "11:00 PM")]
    [InlineData(2400, "12:00 AM")]
    public void FormatsClockTimes(int time, string expected)
    {
        Assert.Equal(expected, CandyHuntRules.FormatClock(time));
    }

    [Fact]
    public void EveryCandyTextKeyIsInDefaultJson()
    {
        foreach (var key in CandyHuntText.TranslationKeys)
            Assert.True(TestStrings.DefaultValues.ContainsKey(key), $"{key} is missing from default.json");
        foreach (var key in TestStrings.DefaultValues.Keys.Where(k => k.StartsWith("candy.")))
            Assert.Contains(key, CandyHuntText.TranslationKeys);
    }

    [Fact]
    public void CountdownNeverGoesNegative()
    {
        Assert.Equal(180, CandyHuntRules.RemainingSeconds(0, 180));
        Assert.Equal(180, CandyHuntRules.RemainingSeconds(-3, 180));
        Assert.Equal(120, CandyHuntRules.RemainingSeconds(60, 180));
        Assert.Equal(1, CandyHuntRules.RemainingSeconds(179.2, 180));
        Assert.Equal(0, CandyHuntRules.RemainingSeconds(180, 180));
        Assert.Equal(0, CandyHuntRules.RemainingSeconds(500, 180));
    }


    [Theory]
    [InlineData(0, "0:00")]
    [InlineData(9, "0:09")]
    [InlineData(59, "0:59")]
    [InlineData(60, "1:00")]
    [InlineData(180, "3:00")]
    [InlineData(125, "2:05")]
    [InlineData(-5, "0:00")]
    public void FormatsCountdown(int seconds, string expected)
    {
        Assert.Equal(expected, CandyHuntRules.FormatTime(seconds));
    }


    [Theory]
    [InlineData(10, 10, true)]
    [InlineData(11, 10, true)]
    [InlineData(10, 11, true)]
    [InlineData(11, 11, true)]
    [InlineData(9, 9, true)]
    [InlineData(8, 10, false)]
    [InlineData(12, 10, false)]
    [InlineData(10, 8, false)]
    public void PickupRangeCoversOwnAndAdjacentTiles(int px, int py, bool expected)
    {
        Assert.Equal(expected, CandyHuntRules.IsWithinPickupRange(px, py, 10, 10));
    }


    [Fact]
    public void GoalReachedAwardsWin()
    {
        Assert.False(CandyHuntRules.HasWon(5, 6));
        Assert.True(CandyHuntRules.HasWon(6, 6));
        Assert.True(CandyHuntRules.HasWon(7, 6));
    }


    [Fact]
    public void PickSpotsReturnsDistinctCandidates()
    {
        List<CandyTile> candidates = Enumerable.Range(0, 20).Select(i => new CandyTile(i, i % 5)).ToList();
        candidates.Add(candidates[0]);
        IReadOnlyList<CandyTile> picked = CandyHuntRules.PickSpots(candidates, 10, new Random(42));
        Assert.Equal(10, picked.Count);
        Assert.Equal(10, picked.Distinct().Count());
        Assert.All(picked, spot => Assert.Contains(spot, candidates));
    }


    [Fact]
    public void PickSpotsHandlesFewerCandidatesThanRequested()
    {
        CandyTile[] candidates = { new(1, 2), new(3, 4) };
        IReadOnlyList<CandyTile> picked = CandyHuntRules.PickSpots(candidates, 10, new Random(7));
        Assert.Equal(2, picked.Count);
        Assert.Equal(candidates.ToHashSet(), picked.ToHashSet());
        Assert.Empty(CandyHuntRules.PickSpots(candidates, 0, new Random(7)));
    }


    [Fact]
    public void PickCandyIdsUsesOnlyExistingCandyItemsAndCycles()
    {
        IReadOnlyList<string> picked = CandyHuntRules.PickCandyIds(20, new Random(123));
        Assert.Equal(20, picked.Count);
        Assert.All(picked, id => Assert.Contains(id, CandyHuntRules.CandyItemIds));
        Assert.Equal(CandyHuntRules.CandyItemIds.Length, CandyHuntRules.PickCandyIds(CandyHuntRules.CandyItemIds.Length, new Random(5)).Distinct().Count());
    }


    [Fact]
    public void PickHuntCandyIdsIncludesExactCursedCount()
    {
        IReadOnlyList<string> picked = CandyHuntRules.PickHuntCandyIds(8, 2, new Random(17));
        Assert.Equal(10, picked.Count);
        Assert.Equal(2, picked.Count(id => id == CandyHuntRules.CursedCandyItemId));
        Assert.Equal(8, picked.Count(id => id != CandyHuntRules.CursedCandyItemId));
        Assert.All(picked.Where(id => id != CandyHuntRules.CursedCandyItemId), id => Assert.Contains(id, CandyHuntRules.CandyItemIds));
        Assert.Empty(CandyHuntRules.PickHuntCandyIds(0, 0, new Random(1)));
    }


    [Fact]
    public void PickRequestsChoosesDistinctVillagersAndCandy()
    {
        CandyVillager[] villagers =
        {
            new("Pam", "Pam"),
            new("Lewis", "Lewis"),
            new("Marnie", "Marnie"),
            new("Penny", "Penny"),
        };
        string[] available = { "(O)221", "(O)608", "(O)223", "(O)221", CandyHuntRules.CursedCandyItemId };
        IReadOnlyList<CandyRequest> requests = CandyHuntRules.PickRequests(villagers, 3, available, new Random(9));
        Assert.Equal(3, requests.Count);
        Assert.Equal(3, requests.Select(r => r.NpcName).Distinct().Count());
        Assert.Equal(3, requests.Select(r => r.ItemId).Distinct().Count());
        Assert.All(requests, request => Assert.Contains(request.ItemId, new[] { "(O)221", "(O)608", "(O)223" }));
        Assert.All(requests, request => Assert.False(request.Fulfilled));
    }


    [Fact]
    public void PickRequestsStopsAtAvailableVillagersOrCandy()
    {
        CandyVillager[] villagers = { new("Pam", "Pam"), new("Lewis", "Lewis") };
        IReadOnlyList<CandyRequest> requests = CandyHuntRules.PickRequests(villagers, 4, new[] { "(O)612", "(O)220", "(O)223" }, new Random(3));
        Assert.Equal(2, requests.Count);
        Assert.Empty(CandyHuntRules.PickRequests(villagers, 0, new[] { "(O)612" }, new Random(3)));
        Assert.Empty(CandyHuntRules.PickRequests(Array.Empty<CandyVillager>(), 3, new[] { "(O)612" }, new Random(3)));
    }


    [Theory]
    [InlineData(10, 10, 10, 10, "here")]
    [InlineData(10, 10, 11, 11, "here")]
    [InlineData(10, 10, 12, 12, "south-east")]
    [InlineData(10, 10, 10, 0, "north")]
    [InlineData(10, 10, 10, 25, "south")]
    [InlineData(10, 10, 30, 10, "east")]
    [InlineData(10, 10, 0, 10, "west")]
    [InlineData(10, 10, 30, 0, "north-east")]
    [InlineData(10, 10, 0, 0, "north-west")]
    [InlineData(10, 10, 30, 25, "south-east")]
    [InlineData(10, 10, 0, 25, "south-west")]
    public void CompassDirectionNamesTheWayToThePumpkin(int fromX, int fromY, int toX, int toY, string expected)
    {
        Assert.Equal(expected, CandyHuntRules.CompassDirection(fromX, fromY, toX, toY));
    }


    [Fact]
    public void PickFinaleSpotPrefersCandidatesAwayFromThePlayer()
    {
        CandyTile[] candidates =
        {
            new(11, 10),
            new(12, 10),
            new(30, 10),
            new(40, 10),
        };
        CandyTile? picked = CandyHuntRules.PickFinaleSpot(candidates, 10, 10, 12, new Random(4));
        Assert.True(picked.HasValue);
        Assert.True(Math.Abs(picked.Value.X - 10) + Math.Abs(picked.Value.Y - 10) >= 12);

        CandyTile? farthest = CandyHuntRules.PickFinaleSpot(new[] { new CandyTile(11, 10), new CandyTile(15, 10), new CandyTile(13, 10) }, 10, 10, 50, new Random(4));
        Assert.Equal(new CandyTile(15, 10), farthest);

        Assert.Null(CandyHuntRules.PickFinaleSpot(Array.Empty<CandyTile>(), 10, 10, 12, new Random(1)));
    }



    [Fact]
    public void HideAreasContainTownCentreTiles()
    {
        Assert.Contains(CandyHuntRules.HideAreas, area => area.Contains(40, 62));
        Assert.Contains(CandyHuntRules.HideAreas, area => area.Contains(60, 70));
        Assert.All(CandyHuntRules.HideAreas, area =>
        {
            Assert.True(area.Width > 0);
            Assert.True(area.Height > 0);
        });
    }


    [Theory]
    [InlineData(true, true, true)]
    [InlineData(false, true, false)]
    [InlineData(true, false, true)]
    [InlineData(false, false, true)]
    public void PrizeGoldIsPaidOncePerTeamWithSharedWalletAndPerPlayerWithSeparateWallets(bool isHost, bool sharedWallet, bool expected)
    {
        Assert.Equal(expected, CandyHuntRules.PaysPrizeGold(isHost, sharedWallet));
    }


    [Fact]
    public void SharedWalletTeamIsPaidTheGoldExactlyOnce()
    {
        bool[] players = { true, false, false };
        Assert.Equal(1, players.Count(isHost => CandyHuntRules.PaysPrizeGold(isHost, sharedWallet: true)));
        Assert.Equal(3, players.Count(isHost => CandyHuntRules.PaysPrizeGold(isHost, sharedWallet: false)));
    }
}
