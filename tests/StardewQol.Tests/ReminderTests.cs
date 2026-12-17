using System.Linq;
using StardewQol.Core;
using Xunit;

namespace StardewQol.Tests;

public class GameDateTests
{
    [Fact]
    public void AbsoluteDayRoundTrips()
    {
        for (int d = 0; d < GameDate.DaysPerYear * 3; d++)
            Assert.Equal(d, GameDate.FromAbsoluteDay(d).AbsoluteDay);
    }

    [Fact]
    public void Spring1Year1IsDayZeroAndWinter28IsLastDayOfYear()
    {
        Assert.Equal(0, new GameDate(1, 0, 1).AbsoluteDay);
        Assert.Equal(new GameDate(2, 0, 1), new GameDate(1, 3, 28).AddDays(1));
    }

    [Theory]
    [InlineData("Spring", 0)]
    [InlineData("FALL", 2)]
    [InlineData("autumn", 2)]
    [InlineData("monsoon", -1)]
    public void ParsesSeasons(string name, int expected) => Assert.Equal(expected, GameDate.ParseSeason(name));

    [Fact]
    public void FormatsForPlayers() => Assert.Equal("Fall 16, Year 2", new GameDate(2, 2, 16).ToString());

    [Theory]
    [InlineData(0, "season.spring")]
    [InlineData(1, "season.summer")]
    [InlineData(2, "season.fall")]
    [InlineData(3, "season.winter")]
    public void MapsSeasonsToTranslationKeys(int index, string key) => Assert.Equal(key, GameDate.SeasonKey(index));
}

public class ReminderTests
{
    private static Reminder Make(GameDate start, int repeat = 0) =>
        new() { Id = 1, Text = "x", StartDay = start.AbsoluteDay, RepeatEveryDays = repeat };

    [Fact]
    public void OneOffIsDueOnlyOnItsDate()
    {
        var r = Make(new GameDate(1, 0, 10));
        Assert.False(r.IsDueOn(new GameDate(1, 0, 9)));
        Assert.True(r.IsDueOn(new GameDate(1, 0, 10)));
        Assert.False(r.IsDueOn(new GameDate(1, 0, 11)));
        Assert.Null(r.NextOn(new GameDate(1, 0, 11)));
    }

    [Fact]
    public void RepeatingIsDueEveryNDaysAcrossSeasonsAndYears()
    {
        var r = Make(new GameDate(1, 0, 25), repeat: 7);
        Assert.True(r.IsDueOn(new GameDate(1, 1, 4)));
        Assert.False(r.IsDueOn(new GameDate(1, 1, 5)));
        Assert.False(r.IsDueOn(new GameDate(1, 0, 18)));
        var yearly = Make(new GameDate(1, 2, 16), repeat: GameDate.DaysPerYear);
        Assert.True(yearly.IsDueOn(new GameDate(5, 2, 16)));
    }

    [Fact]
    public void NextOnFindsTheNextRepeat()
    {
        var r = Make(new GameDate(1, 0, 1), repeat: 3);
        Assert.Equal(new GameDate(1, 0, 1), r.NextOn(new GameDate(1, 0, 1)));
        Assert.Equal(new GameDate(1, 0, 4), r.NextOn(new GameDate(1, 0, 2)));
        Assert.Equal(new GameDate(1, 0, 4), r.NextOn(new GameDate(1, 0, 4)));
    }

}

public class ReminderBookTests
{
    private static readonly GameDate Today = new(1, 1, 10);

    [Fact]
    public void RejectsEmptyTextPastDatesAndBadRepeats()
    {
        var book = new ReminderBook();
        Assert.NotNull(book.TryAdd("  ", Today, 0, Today, out _));
        Assert.NotNull(book.TryAdd("x", new GameDate(1, 1, 9), 0, Today, out _));
        Assert.NotNull(book.TryAdd("x", new GameDate(1, 1, 29), 0, Today, out _));
        Assert.NotNull(book.TryAdd("x", Today, -1, Today, out _));
        Assert.NotNull(book.TryAdd(new string('a', ReminderBook.MaxTextLength + 1), Today, 0, Today, out _));
        Assert.Empty(book.All);
    }

    [Fact]
    public void ReportsStructuredRejectionReasons()
    {
        var book = new ReminderBook();
        Assert.Equal(ReminderErrorCode.EmptyText, book.TryAdd("  ", Today, 0, Today, out _)!.Code);
        Assert.Equal(ReminderBook.MaxTextLength, book.TryAdd(new string('a', ReminderBook.MaxTextLength + 1), Today, 0, Today, out _)!.Number);
        Assert.Equal(ReminderErrorCode.InvalidDate, book.TryAdd("x", new GameDate(1, 1, 29), 0, Today, out _)!.Code);
        ReminderError passed = book.TryAdd("x", new GameDate(1, 1, 9), 0, Today, out _)!;
        Assert.Equal(ReminderErrorCode.DatePassed, passed.Code);
        Assert.Equal(new GameDate(1, 1, 9), passed.Date);
        Assert.Equal(Today, passed.Today);
        ReminderError repeat = book.TryAdd("x", Today, ReminderBook.MaxRepeatDays + 1, Today, out _)!;
        Assert.Equal(ReminderErrorCode.RepeatOutOfRange, repeat.Code);
        Assert.Equal(ReminderBook.MaxRepeatDays, repeat.Number);
    }

    [Fact]
    public void AssignsIncreasingIdsAndAllowsToday()
    {
        var book = new ReminderBook();
        Assert.Null(book.TryAdd("a", Today, 0, Today, out var a));
        Assert.Null(book.TryAdd("b", Today.AddDays(2), 0, Today, out var b));
        Assert.Equal(1, a!.Id);
        Assert.Equal(2, b!.Id);
        Assert.True(book.Remove(1));
        Assert.Null(book.TryAdd("c", Today, 0, Today, out var c));
        Assert.Equal(3, c!.Id);
        Assert.False(book.Remove(42));
    }

    [Fact]
    public void TakeDueDropsOneOffsButKeepsRepeats()
    {
        var book = new ReminderBook();
        book.TryAdd("once", Today, 0, Today, out _);
        book.TryAdd("weekly", Today, 7, Today, out _);
        book.TryAdd("later", Today.AddDays(1), 0, Today, out _);

        var due = book.TakeDue(Today);
        Assert.Equal(new[] { "once", "weekly" }, due.Select(r => r.Text));
        Assert.Equal(new[] { "weekly", "later" }, book.All.Select(r => r.Text));
        Assert.Equal(new[] { "later" }, book.TakeDue(Today.AddDays(1)).Select(r => r.Text));
        Assert.Equal(new[] { "weekly" }, book.TakeDue(Today.AddDays(7)).Select(r => r.Text));
    }

    [Fact]
    public void UpcomingSortsByNextDate()
    {
        var book = new ReminderBook();
        book.TryAdd("far", Today.AddDays(20), 0, Today, out _);
        book.TryAdd("daily", Today, 1, Today, out _);
        book.TryAdd("soon", Today.AddDays(3), 0, Today, out _);
        var upcoming = book.Upcoming(Today.AddDays(1));
        Assert.Equal(new[] { "daily", "soon", "far" }, upcoming.Select(u => u.Reminder.Text));
        Assert.Equal(Today.AddDays(1), upcoming[0].Next);
    }

    [Fact]
    public void PruneExpiredRemovesPassedOneOffs()
    {
        var book = new ReminderBook();
        book.TryAdd("once", Today, 0, Today, out _);
        book.TryAdd("repeat", Today, 5, Today, out _);
        Assert.Equal(1, book.PruneExpired(Today.AddDays(1)));
        Assert.Equal(new[] { "repeat" }, book.All.Select(r => r.Text));
    }

    [Fact]
    public void SerializationRoundTrips()
    {
        var book = new ReminderBook();
        book.TryAdd("Water \"the\" crops", Today, 2, Today, out _);
        var copy = ReminderBook.Deserialize(book.Serialize());
        var r = Assert.Single(copy.All);
        Assert.Equal("Water \"the\" crops", r.Text);
        Assert.Equal(Today, r.Start);
        Assert.Equal(2, r.RepeatEveryDays);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("not json")]
    [InlineData("[{\"Id\":1,\"Text\":\"\",\"StartDay\":0,\"RepeatEveryDays\":0},{\"Id\":2,\"Text\":\"ok\",\"StartDay\":-5,\"RepeatEveryDays\":0}]")]
    public void BadStorageGivesEmptyBook(string? json) => Assert.Empty(ReminderBook.Deserialize(json).All);
}

public class AddCommandTests
{
    private static readonly GameDate Today = new(2, 1, 10);

    private static AddCommand.Parsed Parse(string line)
    {
        AddCommandError? error = AddCommand.TryParse(line.Split(' '), Today, out var parsed);
        Assert.Null(error);
        return parsed!;
    }

    [Fact]
    public void SeasonAndDayDefaultToThisYearOrNext()
    {
        Assert.Equal(new GameDate(2, 2, 16), Parse("fall 16 Fair").Start);
        Assert.Equal(new GameDate(3, 0, 1), Parse("spring 1 New year").Start);
        Assert.Equal(new GameDate(2, 1, 10), Parse("summer 10 Today").Start);
    }

    [Fact]
    public void ExplicitYearAndRepeat()
    {
        var p = Parse("Winter 3 y4 every 14 Check the slimes now");
        Assert.Equal(new GameDate(4, 3, 3), p.Start);
        Assert.Equal(14, p.RepeatEveryDays);
        Assert.Equal("Check the slimes now", p.Text);
    }

    [Fact]
    public void InDaysIsRelativeToToday()
    {
        var p = Parse("in 20 every 1 Daily");
        Assert.Equal(Today.AddDays(20), p.Start);
        Assert.Equal(1, p.RepeatEveryDays);
        Assert.Equal("Daily", p.Text);
    }

    [Theory]
    [InlineData("")]
    [InlineData("spring")]
    [InlineData("monsoon 3 x")]
    [InlineData("spring 29 x")]
    [InlineData("spring 3")]
    [InlineData("spring 3 every 0 x")]
    [InlineData("spring 3 y0 x")]
    [InlineData("in soon x")]
    public void RejectsBadInput(string line)
    {
        string[] args = line.Length == 0 ? new string[0] : line.Split(' ');
        Assert.NotNull(AddCommand.TryParse(args, Today, out _));
    }

    [Fact]
    public void ReportsWhichArgumentWasWrong()
    {
        Assert.Equal(AddCommandErrorCode.NeedSeasonAndDay, AddCommand.TryParse(new[] { "spring" }, Today, out _)!.Code);
        AddCommandError season = AddCommand.TryParse(new[] { "monsoon", "3", "x" }, Today, out _)!;
        Assert.Equal(AddCommandErrorCode.BadSeason, season.Code);
        Assert.Equal("monsoon", season.Argument);
        AddCommandError day = AddCommand.TryParse(new[] { "spring", "29", "x" }, Today, out _)!;
        Assert.Equal(AddCommandErrorCode.BadDay, day.Code);
        Assert.Equal("29", day.Argument);
        Assert.Equal(AddCommandErrorCode.BadYear, AddCommand.TryParse(new[] { "spring", "3", "y0", "x" }, Today, out _)!.Code);
        AddCommandError inDays = AddCommand.TryParse(new[] { "in", "soon", "x" }, Today, out _)!;
        Assert.Equal(AddCommandErrorCode.BadInDays, inDays.Code);
        Assert.Equal("soon", inDays.Argument);
        Assert.Equal(AddCommandErrorCode.BadEvery, AddCommand.TryParse(new[] { "spring", "3", "every", "x" }, Today, out _)!.Code);
        Assert.Equal(AddCommandErrorCode.MissingText, AddCommand.TryParse(new[] { "spring", "3" }, Today, out _)!.Code);
    }
}
