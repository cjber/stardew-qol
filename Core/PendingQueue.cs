using System.Collections.Generic;
using System.Linq;

namespace StardewQol.Core;

/// <summary>Reminders waiting to pop up for one player, tagged with the day they are due so stale reminders are dropped after the day rolls over.</summary>
public sealed class PendingQueue
{
    private readonly Queue<(int Day, Reminder Reminder)> items = new();

    public int Count => items.Count;

    public IEnumerable<int> Ids => items.Select(item => item.Reminder.Id);

    public void Enqueue(Reminder reminder, GameDate day) => items.Enqueue((day.AbsoluteDay, reminder));

    /// <summary>Takes the next reminder due on <paramref name="today"/>, dropping any left over from an earlier day.</summary>
    public bool TryDequeue(GameDate today, out Reminder? reminder)
    {
        while (items.Count > 0)
        {
            (int day, Reminder next) = items.Dequeue();
            if (day == today.AbsoluteDay)
            {
                reminder = next;
                return true;
            }
        }
        reminder = null;
        return false;
    }

    /// <summary>Drops a queued reminder before it shows, for example when the player deletes it.</summary>
    public bool Remove(int id)
    {
        bool removed = false;
        var keep = new Queue<(int Day, Reminder Reminder)>();
        while (items.Count > 0)
        {
            var item = items.Dequeue();
            if (item.Reminder.Id == id)
                removed = true;
            else
                keep.Enqueue(item);
        }
        while (keep.Count > 0)
            items.Enqueue(keep.Dequeue());
        return removed;
    }
}
