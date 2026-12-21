using System;

namespace StardewQol.CaptureShared;

/// <summary>Chooses where the capture farmer stands to pick up a candy without walking.</summary>
public static class CandyStaging
{
    // Adjacent tiles in the order tried. Every one is within the hunt's pickup range.
    private static readonly (int X, int Y)[] PickupOffsets =
    {
        (0, 1),
        (-1, 0),
        (1, 0),
        (0, -1),
        (-1, 1),
        (1, 1),
        (-1, -1),
        (1, -1),
    };

    /// <summary>
    /// Returns the first free tile next to the candy, rotating through the neighbors on later attempts,
    /// or the candy tile itself when every neighbor is blocked.
    /// </summary>
    public static (int X, int Y) PickPickupTile(int candyX, int candyY, Func<int, int, bool> isFree, int attempt = 0)
    {
        int start = ((attempt % PickupOffsets.Length) + PickupOffsets.Length) % PickupOffsets.Length;
        for (int i = 0; i < PickupOffsets.Length; i++)
        {
            (int dx, int dy) = PickupOffsets[(start + i) % PickupOffsets.Length];
            int x = candyX + dx;
            int y = candyY + dy;
            if (isFree(x, y))
                return (x, y);
        }
        return (candyX, candyY);
    }
}
