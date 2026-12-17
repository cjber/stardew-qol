namespace StardewQol.Core;

/// <summary>A custom text reminder shown on <see cref="Start"/> and, when <see cref="RepeatEveryDays"/> is above 0, every that many days after.</summary>
public sealed class Reminder
{
    public int Id { get; set; }
    public string Text { get; set; } = "";

    /// <summary>First date the reminder shows, as days since spring 1 of year 1.</summary>
    public int StartDay { get; set; }

    /// <summary>0 shows the reminder once; above 0 repeats it every that many days.</summary>
    public int RepeatEveryDays { get; set; }

    /// <summary>Absolute day the reminder last popped up, so reloading or joining mid-day never shows it twice.</summary>
    public int? LastShownDay { get; set; }

    public GameDate Start => GameDate.FromAbsoluteDay(StartDay);

    public bool Repeats => RepeatEveryDays > 0;

    public bool IsDueOn(GameDate today)
    {
        int offset = today.AbsoluteDay - StartDay;
        if (offset < 0)
            return false;
        return Repeats ? offset % RepeatEveryDays == 0 : offset == 0;
    }

    /// <summary>The next date on or after <paramref name="from"/> the reminder shows, or null when it never will again.</summary>
    public GameDate? NextOn(GameDate from)
    {
        int offset = from.AbsoluteDay - StartDay;
        if (offset <= 0)
            return Start;
        if (!Repeats)
            return null;
        int remainder = offset % RepeatEveryDays;
        return from.AddDays(remainder == 0 ? 0 : RepeatEveryDays - remainder);
    }
}
