using System.Collections.Generic;
using System.Linq;

namespace StardewQol.Core;

/// <summary>A tile a wedding guest stands on and the direction they face (0 up, 1 right, 2 down, 3 left).</summary>
public readonly record struct WeddingGuestSeat(int X, int Y, int Direction);

/// <summary>Decides which online players are wedding guests and where each one stands.</summary>
public static class WeddingGuestSeating
{
    /// <summary>The seats beside the altar on the Town map, filled in order.</summary>
    public static readonly IReadOnlyList<WeddingGuestSeat> Seats = new[]
    {
        new WeddingGuestSeat(29, 64, 0),
        new WeddingGuestSeat(25, 64, 0),
        new WeddingGuestSeat(30, 64, 0),
        new WeddingGuestSeat(24, 64, 0),
        new WeddingGuestSeat(31, 64, 0),
        new WeddingGuestSeat(23, 64, 0),
        new WeddingGuestSeat(32, 64, 0),
    };

    /// <summary>Where guests beyond the seats stand: the back row the game itself uses for other players.</summary>
    public static readonly WeddingGuestSeat OverflowStart = new(29, 69, 0);

    /// <summary>
    /// Assign every online player except the couple to a seat. Guests are ordered by player ID so every
    /// client in a multiplayer game seats the same player on the same tile.
    /// </summary>
    /// <param name="onlinePlayerIds">IDs of the players online when the wedding starts.</param>
    /// <param name="marryingPlayerId">The player getting married.</param>
    /// <param name="spousePlayerId">The player they are marrying, or <c>null</c> when marrying a villager.</param>
    public static IReadOnlyList<(long PlayerId, WeddingGuestSeat Seat)> Assign(
        IEnumerable<long> onlinePlayerIds,
        long marryingPlayerId,
        long? spousePlayerId)
    {
        var guests = onlinePlayerIds
            .Where(id => IsGuest(id, marryingPlayerId, spousePlayerId))
            .Distinct()
            .OrderBy(id => id)
            .ToList();

        var result = new List<(long, WeddingGuestSeat)>(guests.Count);
        for (int i = 0; i < guests.Count; i++)
        {
            WeddingGuestSeat seat = i < Seats.Count
                ? Seats[i]
                : OverflowStart with { X = OverflowStart.X + i - Seats.Count };
            result.Add((guests[i], seat));
        }
        return result;
    }

    /// <summary>Whether a player is a guest at a wedding (not one of the couple).</summary>
    public static bool IsGuest(long playerId, long marryingPlayerId, long? spousePlayerId)
        => playerId != marryingPlayerId && playerId != spousePlayerId;
}
