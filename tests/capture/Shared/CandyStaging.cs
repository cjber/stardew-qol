using System;
using System.Collections.Generic;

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
    /// Returns a free tile next to the candy, rotating through the eligible tiles on later attempts,
    /// or the candy tile itself when every neighbor is blocked.
    /// </summary>
    public static (int X, int Y) PickPickupTile(int candyX, int candyY, Func<int, int, bool> isFree, int attempt = 0)
    {
        List<(int X, int Y)> free = new();
        foreach ((int dx, int dy) in PickupOffsets)
        {
            int x = candyX + dx;
            int y = candyY + dy;
            if (isFree(x, y))
                free.Add((x, y));
        }
        if (free.Count == 0)
            return (candyX, candyY);
        int index = ((attempt % free.Count) + free.Count) % free.Count;
        return free[index];
    }
}
