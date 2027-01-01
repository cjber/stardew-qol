using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

namespace StardewQol.Core;

/// <summary>One player's reminders: validation, due checks and JSON storage.</summary>
public sealed class ReminderBook
{
    public const int MaxTextLength = 200;
    public const int MaxRepeatDays = GameDate.DaysPerYear * 10;

    private readonly List<Reminder> reminders = new();

    public IReadOnlyList<Reminder> All => reminders;

    /// <summary>Adds a reminder, or returns why it was rejected and adds nothing.</summary>
    /// <param name="reservedIds">IDs still in use outside the book: a one-off waiting to pop up has already left it.</param>
    public ReminderError? TryAdd(
        string text,
        GameDate start,
        int repeatEveryDays,
        GameDate today,
        out Reminder? added,
        IEnumerable<int>? reservedIds = null)
    {
        added = null;
        text = (text ?? "").Trim();
        if (text.Length == 0)
            return new ReminderError(ReminderErrorCode.EmptyText);
        if (text.Length > MaxTextLength)
            return new ReminderError(ReminderErrorCode.TextTooLong, Number: MaxTextLength);
        if (!start.IsValid)
            return new ReminderError(ReminderErrorCode.InvalidDate);
        if (start < today)
            return new ReminderError(ReminderErrorCode.DatePassed, Date: start, Today: today);
        if (repeatEveryDays < 0 || repeatEveryDays > MaxRepeatDays)
            return new ReminderError(ReminderErrorCode.RepeatOutOfRange, Number: MaxRepeatDays);

        added = new Reminder
        {
            Id = reminders.Select(r => r.Id).Concat(reservedIds ?? Enumerable.Empty<int>()).DefaultIfEmpty(0).Max() + 1,
            Text = text,
            StartDay = start.AbsoluteDay,
            RepeatEveryDays = repeatEveryDays,
        };
        reminders.Add(added);
        return null;
    }

    public bool Remove(int id) => reminders.RemoveAll(r => r.Id == id) > 0;

    /// <summary>Reminders due today that have not shown yet today, in ID order. One-off reminders are dropped from the book, since they will not show again.</summary>
    public List<Reminder> TakeDue(GameDate today)
    {
        List<Reminder> due = reminders
            .Where(r => r.IsDueOn(today) && r.LastShownDay != today.AbsoluteDay)
            .OrderBy(r => r.Id)
            .ToList();
        foreach (Reminder r in due)
            r.LastShownDay = today.AbsoluteDay;
        reminders.RemoveAll(r => !r.Repeats && r.IsDueOn(today));
        return due;
    }

    /// <summary>Drops one-off reminders whose date is before today, for example after a save was loaded from an older backup.</summary>
    public int PruneExpired(GameDate today) => reminders.RemoveAll(r => r.NextOn(today) is null);

    /// <summary>Reminders ordered by when they next show, starting from today.</summary>
    public List<(Reminder Reminder, GameDate Next)> Upcoming(GameDate today) =>
        reminders
            .Select(r => (Reminder: r, Next: r.NextOn(today)))
            .Where(x => x.Next is not null)
            .Select(x => (x.Reminder, x.Next!.Value))
            .OrderBy(x => x.Item2.AbsoluteDay)
            .ThenBy(x => x.Reminder.Id)
            .ToList();

    public string Serialize() => JsonSerializer.Serialize(reminders);

    /// <summary>Loads a book from <see cref="Serialize"/> output. Blank or unreadable input gives an empty book; invalid entries are skipped.</summary>
    public static ReminderBook Deserialize(string? json)
    {
        var book = new ReminderBook();
        if (string.IsNullOrWhiteSpace(json))
            return book;
        List<Reminder>? loaded;
        try
        {
            loaded = JsonSerializer.Deserialize<List<Reminder>>(json);
        }
        catch (JsonException)
        {
            return book;
        }
        foreach (Reminder r in loaded ?? new List<Reminder>())
        {
            if (r is null || string.IsNullOrWhiteSpace(r.Text) || r.StartDay < 0 || r.RepeatEveryDays < 0 || r.LastShownDay < 0 || book.reminders.Any(x => x.Id == r.Id))
                continue;
            book.reminders.Add(r);
        }
        return book;
    }
}
