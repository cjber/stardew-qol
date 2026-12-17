using System.Collections.Generic;
using StardewQol.Core;
using Xunit;

public class CandyHuntReachabilityTests
{
    [Fact]
    public void ReachableTilesStaysInsideBounds()
    {
        CandyArea bounds = new(0, 0, 3, 2);
        HashSet<CandyTile> reachable = CandyHuntRules.ReachableTiles(
            new CandyTile(0, 0),
            bounds,
            spot => true);
        Assert.Equal(6, reachable.Count);
        Assert.DoesNotContain(new CandyTile(3, 0), reachable);
        Assert.DoesNotContain(new CandyTile(0, 2), reachable);
    }

    [Fact]
    public void ReachableTilesStopsAtBlockedTiles()
    {
        CandyArea bounds = new(0, 0, 5, 5);
        HashSet<CandyTile> wall = new()
        {
            new CandyTile(2, 0),
            new CandyTile(2, 1),
            new CandyTile(2, 2),
            new CandyTile(2, 3),
            new CandyTile(2, 4),
        };
        HashSet<CandyTile> reachable = CandyHuntRules.ReachableTiles(
            new CandyTile(0, 0),
            bounds,
            spot => !wall.Contains(spot));
        Assert.Contains(new CandyTile(1, 4), reachable);
        Assert.DoesNotContain(new CandyTile(2, 2), reachable);
        Assert.DoesNotContain(new CandyTile(3, 2), reachable);
    }

    [Fact]
    public void ReachableTilesDoesNotMoveDiagonally()
    {
        CandyArea bounds = new(0, 0, 2, 2);
        HashSet<CandyTile> blocked = new()
        {
            new CandyTile(1, 0),
            new CandyTile(0, 1),
        };
        HashSet<CandyTile> reachable = CandyHuntRules.ReachableTiles(
            new CandyTile(0, 0),
            bounds,
            spot => !blocked.Contains(spot));
        Assert.Contains(new CandyTile(0, 0), reachable);
        Assert.DoesNotContain(new CandyTile(1, 1), reachable);
    }

    [Fact]
    public void ReachableTilesIsEmptyWhenStartIsOutsideBounds()
    {
        HashSet<CandyTile> reachable = CandyHuntRules.ReachableTiles(
            new CandyTile(-1, 0),
            new CandyArea(0, 0, 3, 3),
            spot => true);
        Assert.Empty(reachable);
    }
}
