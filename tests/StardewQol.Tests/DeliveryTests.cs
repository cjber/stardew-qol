using System.Linq;
using StardewQol.Core;
using Xunit;

namespace StardewQol.Tests;

public class SameDayDeliveryTests
{
    private static readonly GameDate Today = new(2, 1, 10);

    [Fact]
    public void TakeDueDoesNotReturnTheSameReminderTwiceInOneDay()
    {
        var book = new ReminderBook();
        book.TryAdd("weekly", Today, 7, Today, out _);

        Assert.Single(book.TakeDue(Today));
        Assert.Empty(book.TakeDue(Today));
        Assert.Single(book.TakeDue(Today.AddDays(7)));
        Assert.Empty(book.TakeDue(Today.AddDays(7)));
    }

    [Fact]
    public void ReloadingAfterAShowDoesNotShowItAgainThatDay()
    {
        var book = new ReminderBook();
        book.TryAdd("weekly", Today, 7, Today, out _);
        book.TryAdd("once", Today, 0, Today, out _);
        Assert.Equal(2, book.TakeDue(Today).Count);

        var reloaded = ReminderBook.Deserialize(book.Serialize());
        Assert.Empty(reloaded.TakeDue(Today));
        Assert.Single(reloaded.TakeDue(Today.AddDays(7)));
    }

    [Fact]
    public void ReloadingBeforeAShowStillShowsItThatDay()
    {
        var book = new ReminderBook();
        book.TryAdd("weekly", Today, 7, Today, out _);
        var reloaded = ReminderBook.Deserialize(book.Serialize());
        Assert.Single(reloaded.TakeDue(Today));
    }

    [Fact]
    public void LegacyStoredReminderWithoutLastShownDayShowsOnSpring1Year1()
    {
        string legacy = "[{\"Id\":1,\"Text\":\"old save\",\"StartDay\":0,\"RepeatEveryDays\":112}]";
        var book = ReminderBook.Deserialize(legacy);
        Assert.Single(book.TakeDue(new GameDate(1, 0, 1)));
        Assert.Empty(book.TakeDue(new GameDate(1, 0, 1)));
    }

    [Fact]
    public void CorruptLastShownDayIsSkipped()
    {
        string json = "[{\"Id\":1,\"Text\":\"bad\",\"StartDay\":0,\"RepeatEveryDays\":0,\"LastShownDay\":-5}]";
        Assert.Empty(ReminderBook.Deserialize(json).All);
    }
}

public class PendingQueueTests
{
    private static readonly GameDate Today = new(2, 1, 10);

    private static Reminder Make(int id, GameDate start) =>
        new() { Id = id, Text = $"note {id}", StartDay = start.AbsoluteDay, RepeatEveryDays = 0 };

    [Fact]
    public void DropsRemindersLeftOverFromAnEarlierDay()
    {
        var queue = new PendingQueue();
        var stale = Make(1, Today.AddDays(-1));
        var fresh = Make(2, Today);
        queue.Enqueue(stale, Today.AddDays(-1));
        queue.Enqueue(fresh, Today);

        Assert.True(queue.TryDequeue(Today, out Reminder? first));
        Assert.Equal(2, first!.Id);
        Assert.False(queue.TryDequeue(Today, out _));
        Assert.Equal(0, queue.Count);
    }

    [Fact]
    public void RemovingAQueuedReminderCancelsIt()
    {
        var queue = new PendingQueue();
        queue.Enqueue(Make(1, Today), Today);
        queue.Enqueue(Make(2, Today), Today);

        Assert.True(queue.Remove(1));
        Assert.False(queue.Remove(1));
        Assert.False(queue.Remove(99));
        Assert.True(queue.TryDequeue(Today, out Reminder? next));
        Assert.Equal(2, next!.Id);
        Assert.False(queue.TryDequeue(Today, out _));
    }

    [Fact]
    public void AddingReminderWhileOneOffForTodayIsQueuedDoesNotReuseItsId()
    {
        var today = new GameDate(1, 0, 1);
        var day6 = new GameDate(1, 0, 6);
        var book = new ReminderBook();
        var queue = new PendingQueue();

        Assert.Null(book.TryAdd("today note", today, 0, today, out Reminder? first, queue.Ids));
        foreach (Reminder due in book.TakeDue(today))
            queue.Enqueue(due, today);

        Assert.Null(book.TryAdd("day 6 note", day6, 0, today, out Reminder? second, queue.Ids));
        Assert.NotEqual(first!.Id, second!.Id);

        Assert.True(book.Remove(second.Id));
        queue.Remove(second.Id);

        Assert.True(queue.TryDequeue(today, out Reminder? dequeued));
        Assert.Equal(first.Id, dequeued!.Id);
        Assert.Equal("today note", dequeued.Text);
    }
}
