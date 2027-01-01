using System;
using System.Collections.Generic;
using System.Linq;
using StardewQol.Core;
using Xunit;

public class CandyHuntSessionTests
{
    [Fact]
    public void StartBeginsCountdownAtFullTime()
    {
        CandyHuntSession session = new();
        Assert.False(session.Active);
        session.Start(6, 180);
        Assert.True(session.Active);
        Assert.Equal(CandyHuntStages.Candy, session.Stage);
        Assert.Equal(6, session.Goal);
        Assert.Equal(180, session.TotalSeconds);
        Assert.Equal(0, session.Collected);
        Assert.Equal(0, session.Score);
        Assert.Equal(180, session.RemainingSeconds);
    }

    [Fact]
    public void AdvanceCountsDownAndSignalsTimeout()
    {
        CandyHuntSession session = new();
        session.Start(6, 60);
        Assert.False(session.Advance(30));
        Assert.Equal(30, session.RemainingSeconds);
        Assert.False(session.Advance(29.5));
        Assert.Equal(1, session.RemainingSeconds);
        Assert.True(session.Advance(0.5));
        Assert.Equal(0, session.RemainingSeconds);
        Assert.True(session.Advance(10));
    }

    [Fact]
    public void InactiveSessionIgnoresAdvanceCollectAndRequests()
    {
        CandyHuntSession session = new();
        Assert.False(session.Advance(50));
        Assert.Equal(0, session.Collect(10));
        session.CollectCursed(20);
        Assert.False(session.CompleteRequest("Pam", 50));
        Assert.Equal(0, session.Collected);
        Assert.Equal(0, session.Score);
        Assert.False(session.HasWon);
    }

    [Fact]
    public void CollectSweetIncrementsCountAndScore()
    {
        CandyHuntSession session = new();
        session.Start(3, 90);
        Assert.Equal(1, session.Collect(10));
        Assert.Equal(10, session.Score);
        Assert.False(session.HasWon);
        Assert.Equal(2, session.Collect(10));
        Assert.False(session.HasWon);
        Assert.Equal(3, session.Collect(10));
        Assert.True(session.HasWon);
        Assert.Equal(30, session.Score);
    }

    [Fact]
    public void CursedCandyCostsScoreWithoutCountingTowardGoal()
    {
        CandyHuntSession session = new();
        session.Start(3, 90);
        session.Collect(10);
        session.CollectCursed(25);
        Assert.Equal(1, session.Collected);
        Assert.Equal(-15, session.Score);
        Assert.False(session.HasWon);
    }

    [Fact]
    public void RequestOnlyCompletesOnceAndAddsScore()
    {
        CandyHuntSession session = new();
        List<CandyRequest> requests = new()
        {
            new CandyRequest { NpcName = "Pam", NpcDisplayName = "Pam", ItemId = "(O)608" },
            new CandyRequest { NpcName = "Lewis", NpcDisplayName = "Lewis", ItemId = "(O)221" },
        };
        session.Start(3, 90, requests);
        Assert.Equal(2, session.Requests.Count);
        Assert.True(session.CompleteRequest("Pam", 50));
        Assert.Equal(50, session.Score);
        Assert.True(session.Requests[0].Fulfilled);
        Assert.False(session.CompleteRequest("Pam", 50));
        Assert.False(session.CompleteRequest("Nobody", 50));
        Assert.Equal(50, session.Score);
    }

    [Fact]
    public void EnterFinaleAddsTimeBonusAndRunsFinaleClock()
    {
        CandyHuntSession session = new();
        session.Start(2, 60);
        session.Collect(10);
        session.Collect(10);
        session.Advance(15);
        session.EnterFinale(45, 2);
        Assert.Equal(CandyHuntStages.Finale, session.Stage);
        Assert.Equal(110, session.Score);
        Assert.Equal(45, session.FinaleTotalSeconds);
        Assert.Equal(45, session.FinaleRemainingSeconds);
        Assert.False(session.Advance(20));
        Assert.Equal(25, session.FinaleRemainingSeconds);
        Assert.True(session.Advance(30));
        session.AwardFinaleBonus(80);
        Assert.Equal(190, session.Score);
        Assert.True(session.HasWon);
    }

    [Fact]
    public void FinishCandyStageAddsTimeBonusWithoutFinale()
    {
        CandyHuntSession session = new();
        session.Start(2, 60);
        session.Collect(10);
        session.Advance(10);
        session.FinishCandyStage(1);
        Assert.Equal(CandyHuntStages.Candy, session.Stage);
        Assert.Equal(60, session.Score);
    }

    [Fact]
    public void RemoteStateSyncsGoalCountdownScoreStageAndRequests()
    {
        CandyHuntSession host = new();
        List<CandyRequest> requests = new()
        {
            new CandyRequest { NpcName = "Pam", NpcDisplayName = "Pam", ItemId = "(O)608" },
        };
        host.Start(6, 180, requests);
        host.Advance(45);
        host.Collect(10);
        host.Collect(10);
        host.CompleteRequest("Pam", 50);
        host.EnterFinale(45, 1);
        host.Advance(5);
        CandyStateMessage message = CandyStateMessage.From(host, new CandyTile(40, 60));

        CandyHuntSession client = new();
        client.ApplyRemote(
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
        Assert.True(client.Active);
        Assert.Equal(CandyHuntStages.Finale, client.Stage);
        Assert.Equal(6, client.Goal);
        Assert.Equal(180, client.TotalSeconds);
        Assert.Equal(2, client.Collected);
        Assert.Equal(135, client.RemainingSeconds);
        Assert.Equal(205, client.Score);
        Assert.Equal(45, client.FinaleTotalSeconds);
        Assert.Equal(40, client.FinaleRemainingSeconds);
        Assert.Single(client.Requests);
        Assert.True(client.Requests[0].Fulfilled);

        message = CandyStateMessage.From(host, new CandyTile(40, 60));
        Assert.Equal(40, message.FinaleX);
        Assert.Equal(60, message.FinaleY);
        Assert.Single(message.Requests);
    }

    [Fact]
    public void RemoteInactiveStateResetsLocalSession()
    {
        CandyHuntSession session = new();
        session.Start(6, 180);
        session.Collect(10);
        session.ApplyRemote(active: false, collected: 0, goal: 0, totalSeconds: 0, remainingSeconds: 0);
        Assert.False(session.Active);
        Assert.Equal(CandyHuntStages.None, session.Stage);
        Assert.Equal(0, session.Collected);
        Assert.Equal(0, session.ElapsedSeconds);
        Assert.Equal(0, session.Score);
    }

    [Fact]
    public void RemoteStateClampsBadValues()
    {
        CandyHuntSession session = new();
        session.ApplyRemote(active: true, collected: -4, goal: 0, totalSeconds: 0, remainingSeconds: 50);
        Assert.True(session.Active);
        Assert.Equal(0, session.Collected);
        Assert.Equal(1, session.Goal);
        Assert.Equal(1, session.TotalSeconds);
        Assert.Equal(0, session.ElapsedSeconds);
        Assert.Equal(1, session.RemainingSeconds);
    }

    [Fact]
    public void RequestHandInWithWrongItemIsRejectedAndKeepsRequestOpen()
    {
        CandyHuntSession session = new();
        session.Start(6, 180, new[] { new CandyRequest { NpcName = "Pam", NpcDisplayName = "Pam", ItemId = "(O)223" } });
        Assert.False(session.CompleteRequest("Pam", 50, "(O)220"));
        Assert.Equal(0, session.Score);
        Assert.False(session.Requests[0].Fulfilled);
        Assert.True(session.CompleteRequest("Pam", 50, "(O)223"));
        Assert.Equal(50, session.Score);
    }

    [Fact]
    public void SecondHandInForTheSameRequestPaysOnlyOnce()
    {
        CandyHuntSession session = new();
        session.Start(6, 180, new[] { new CandyRequest { NpcName = "Pam", NpcDisplayName = "Pam", ItemId = "(O)223" } });
        Assert.True(session.CompleteRequest("Pam", 50, "(O)223"));
        Assert.False(session.CompleteRequest("Pam", 50, "(O)223"));
        Assert.Equal(50, session.Score);
    }

    [Fact]
    public void RequestHandInAfterTheCandyStageIsRejected()
    {
        CandyHuntSession session = new();
        session.Start(1, 180, new[] { new CandyRequest { NpcName = "Pam", NpcDisplayName = "Pam", ItemId = "(O)223" } });
        session.EnterFinale(45, 1);
        int score = session.Score;
        Assert.False(session.CompleteRequest("Pam", 50, "(O)223"));
        Assert.Equal(score, session.Score);
    }

    [Fact]
    public void TopUpRequestsFillsThreeWishesAfterEmptyStart()
    {
        CandyHuntSession session = new();
        session.Start(6, 180);
        Assert.Empty(session.Requests);

        CandyVillager[] villagers =
        {
            new("Pam", "Pam"),
            new("Lewis", "Lewis"),
            new("Robin", "Robin"),
            new("Linus", "Linus"),
        };
        string[] sweets = { "(O)612", "(O)220", "(O)223", "(O)221" };

        IReadOnlyList<CandyRequest> added = session.TopUpRequests(villagers, CandyHuntRules.RequestCount, sweets, Array.Empty<string>(), new Random(1));
        Assert.Equal(CandyHuntRules.RequestCount, added.Count);
        Assert.Equal(CandyHuntRules.RequestCount, session.Requests.Count);
        Assert.Equal(CandyHuntRules.RequestCount, session.Requests.Select(r => r.NpcName).Distinct().Count());
        Assert.Equal(CandyHuntRules.RequestCount, session.Requests.Select(r => r.ItemId).Distinct().Count());
    }

    [Fact]
    public void TopUpRequestsAddsOnlyMissingWishesWithoutChangingOrRepeatingExistingOnes()
    {
        CandyHuntSession session = new();
        session.Start(6, 180, new[]
        {
            new CandyRequest { NpcName = "Pam", NpcDisplayName = "Pam", ItemId = "(O)612" },
        });

        CandyVillager[] villagers =
        {
            new("Pam", "Pam"),
            new("Lewis", "Lewis"),
            new("Robin", "Robin"),
            new("Linus", "Linus"),
        };
        string[] sweets = { "(O)612", "(O)220", "(O)223", "(O)221" };

        IReadOnlyList<CandyRequest> added = session.TopUpRequests(villagers, CandyHuntRules.RequestCount, sweets, Array.Empty<string>(), new Random(2));
        Assert.Equal(2, added.Count);
        Assert.Equal(CandyHuntRules.RequestCount, session.Requests.Count);
        Assert.Equal("Pam", session.Requests[0].NpcName);
        Assert.Equal("(O)612", session.Requests[0].ItemId);
        Assert.Equal(CandyHuntRules.RequestCount, session.Requests.Select(r => r.NpcName).Distinct().Count());
        Assert.Equal(CandyHuntRules.RequestCount, session.Requests.Select(r => r.ItemId).Distinct().Count());

        Assert.Empty(session.TopUpRequests(villagers, CandyHuntRules.RequestCount, sweets, Array.Empty<string>(), new Random(3)));
    }

    [Fact]
    public void TopUpRequestsCountsFulfilledWishesTowardLimit()
    {
        CandyHuntSession session = new();
        session.Start(6, 180, new[]
        {
            new CandyRequest { NpcName = "Pam", NpcDisplayName = "Pam", ItemId = "(O)612" },
            new CandyRequest { NpcName = "Lewis", NpcDisplayName = "Lewis", ItemId = "(O)220" },
        });
        Assert.True(session.CompleteRequest("Pam", 50, "(O)612"));

        CandyVillager[] villagers =
        {
            new("Pam", "Pam"),
            new("Lewis", "Lewis"),
            new("Robin", "Robin"),
            new("Linus", "Linus"),
        };
        string[] sweets = { "(O)612", "(O)220", "(O)223", "(O)221" };

        IReadOnlyList<CandyRequest> added = session.TopUpRequests(villagers, CandyHuntRules.RequestCount, sweets, Array.Empty<string>(), new Random(4));
        CandyRequest third = Assert.Single(added);
        Assert.Equal(CandyHuntRules.RequestCount, session.Requests.Count);
        Assert.NotEqual("Pam", third.NpcName);
        Assert.NotEqual("Lewis", third.NpcName);
        Assert.NotEqual("(O)612", third.ItemId);
        Assert.NotEqual("(O)220", third.ItemId);
        Assert.True(session.Requests[0].Fulfilled);

        Assert.Empty(session.TopUpRequests(villagers, CandyHuntRules.RequestCount, sweets, Array.Empty<string>(), new Random(5)));
    }

    [Fact]
    public void TopUpRequestsDoesNothingInFinaleOrWhenInactive()
    {
        CandyVillager[] villagers =
        {
            new("Pam", "Pam"),
            new("Lewis", "Lewis"),
            new("Robin", "Robin"),
        };
        string[] sweets = { "(O)612", "(O)220", "(O)223" };

        CandyHuntSession inactive = new();
        Assert.Empty(inactive.TopUpRequests(villagers, CandyHuntRules.RequestCount, sweets, Array.Empty<string>(), new Random(1)));
        Assert.Empty(inactive.Requests);

        CandyHuntSession finale = new();
        finale.Start(1, 180);
        finale.EnterFinale(45, 1);
        Assert.Empty(finale.TopUpRequests(villagers, CandyHuntRules.RequestCount, sweets, Array.Empty<string>(), new Random(1)));
        Assert.Empty(finale.Requests);
    }

    [Fact]
    public void TopUpRequestsAsksOnlyForCarriedSweetsWhenOneCandyEndsTheStage()
    {
        CandyHuntSession session = new();
        session.Start(2, 180);
        session.Collect(10);

        CandyVillager[] villagers = { new("Pam", "Pam"), new("Lewis", "Lewis") };
        IReadOnlyList<CandyRequest> added = session.TopUpRequests(
            villagers, CandyHuntRules.RequestCount, new[] { "(O)220", "(O)223" }, new[] { "(O)612" }, new Random(1));
        Assert.Equal("(O)612", Assert.Single(added).ItemId);
    }
}
