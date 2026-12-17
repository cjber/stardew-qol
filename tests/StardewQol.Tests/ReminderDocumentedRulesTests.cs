using System.Linq;
using StardewQol.Core;
using Xunit;

namespace StardewQol.Tests;

public class RepeatOptionsTests
{
    [Fact]
    public void MenuOffersEveryRepeatChoiceListedInReadme()
    {
        Assert.Equal(
            new[] { 0, 1, 2, 3, 4, 5, 6, 7, 10, 14, 21, 28, 56, 112 },
            RepeatOptions.Steps);
    }

    [Theory]
    [InlineData(0, "repeat.label.once")]
    [InlineData(1, "repeat.label.every_day")]
    [InlineData(2, "repeat.label.every_days")]
    [InlineData(7, "repeat.label.every_week")]
    [InlineData(28, "repeat.label.every_season")]
    [InlineData(112, "repeat.label.every_year")]
    public void RepeatChoicesMapToTheirTranslationKeys(int days, string labelKey)
    {
        Assert.Equal(labelKey, RepeatOptions.LabelKey(days));
        Assert.Equal(days == 1 ? "repeat.phrase.every_day" : "repeat.phrase.every_days", RepeatOptions.PhraseKey(days));
    }

    [Fact]
    public void EveryMenuChoiceCanBeAddedToday()
    {
        var today = new GameDate(1, 0, 1);
        foreach (int days in RepeatOptions.Steps)
        {
            var book = new ReminderBook();
            Assert.Null(book.TryAdd("note", today, days, today, out _));
            Assert.Single(book.All);
        }
    }
}

public class ReminderConfigDefaultsTests
{
    [Fact]
    public void DefaultsMatchReadmeConfigTable()
    {
        Assert.Equal("F7", ConfigDefaults.RemindersMenuKey);
        Assert.True(ConfigDefaults.RemindersEnabled);
        Assert.False(ConfigDefaults.AlsoShowHudMessage);
        Assert.True(ConfigDefaults.PlaySound);
    }
}

public class ReminderConfigRulesTests
{
    [Theory]
    [InlineData(null, "F7")]
    [InlineData("", "F7")]
    [InlineData("   ", "F7")]
    [InlineData("LeftShift + R", "LeftShift + R")]
    [InlineData("  F8  ", "F8")]
    public void BlankMenuKeyFallsBackToDefault(string? configured, string expected) =>
        Assert.Equal(expected, ConfigRules.MenuKeyOrDefault(configured, ConfigDefaults.RemindersMenuKey));
}

public class RemoveCommandTests
{
    [Theory]
    [InlineData(new[] { "3" }, true, 3)]
    [InlineData(new[] { "#12" }, true, 12)]
    [InlineData(new string[0], false, 0)]
    [InlineData(new[] { "3", "4" }, false, 0)]
    [InlineData(new[] { "soon" }, false, 0)]
    public void ParsesOneIdWithOptionalHash(string[] args, bool expected, int expectedId)
    {
        Assert.Equal(expected, RemoveCommand.TryParse(args, out int id));
        Assert.Equal(expectedId, id);
    }
}

public class DocumentedExampleTests
{
    private static readonly GameDate Today = new(2, 1, 10);

    private static AddCommand.Parsed Parse(string line)
    {
        AddCommandError? error = AddCommand.TryParse(line.Split(' '), Today, out var parsed);
        Assert.Null(error);
        return parsed!;
    }

    [Fact]
    public void ReadmeConsoleExamplesParseAsShown()
    {
        var fair = Parse("fall 16 every 112 Stardew Valley Fair: bring 9 items");
        Assert.Equal(new GameDate(2, 2, 16), fair.Start);
        Assert.Equal(112, fair.RepeatEveryDays);
        Assert.Equal("Stardew Valley Fair: bring 9 items", fair.Text);

        var cask = Parse("in 3 Check the cask");
        Assert.Equal(Today.AddDays(3), cask.Start);
        Assert.Equal(0, cask.RepeatEveryDays);
        Assert.Equal("Check the cask", cask.Text);
    }

    [Fact]
    public void RepeatingReminderShowsOnEachDateUntilDeleted()
    {
        var book = new ReminderBook();
        Assert.Null(book.TryAdd("fair", Today, 112, Today, out var added));
        Assert.Equal("fair", Assert.Single(book.TakeDue(Today)).Text);
        Assert.Single(book.TakeDue(Today.AddDays(112)));
        Assert.True(book.Remove(added!.Id));
        Assert.Empty(book.TakeDue(Today.AddDays(224)));
    }
}
