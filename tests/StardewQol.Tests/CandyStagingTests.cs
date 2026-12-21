using System.Collections.Generic;
using StardewQol.CaptureShared;
using Xunit;

public class CandyStagingTests
{
    [Fact]
    public void PickPickupTileChoosesFreeAdjacentTile()
    {
        (int X, int Y) = CandyStaging.PickPickupTile(10, 10, (_, _) => true);
        Assert.NotEqual((10, 10), (X, Y));
        Assert.InRange(System.Math.Abs(X - 10), 0, 1);
        Assert.InRange(System.Math.Abs(Y - 10), 0, 1);
    }

    [Fact]
    public void PickPickupTileSkipsBlockedTiles()
    {
        HashSet<(int, int)> blocked = new()
        {
            (10, 11),
            (9, 10),
            (11, 10),
            (10, 9),
            (9, 11),
            (11, 11),
            (9, 9),
        };
        (int X, int Y) = CandyStaging.PickPickupTile(10, 10, (x, y) => !blocked.Contains((x, y)));
        Assert.Equal((11, 9), (X, Y));
    }

    [Fact]
    public void PickPickupTileRotatesOnRetries()
    {
        (int firstX, int firstY) = CandyStaging.PickPickupTile(10, 10, (_, _) => true, 0);
        (int secondX, int secondY) = CandyStaging.PickPickupTile(10, 10, (_, _) => true, 1);
        Assert.NotEqual((firstX, firstY), (secondX, secondY));
    }

    [Fact]
    public void PickPickupTileFallsBackToCandyTileWhenSurrounded()
    {
        (int X, int Y) = CandyStaging.PickPickupTile(10, 10, (_, _) => false, 3);
        Assert.Equal((10, 10), (X, Y));
    }
}
