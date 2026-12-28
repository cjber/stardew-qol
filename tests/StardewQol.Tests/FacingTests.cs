using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using StardewQol.Core;
using Xunit;

namespace StardewQol.Tests;

public class FacingLockStateTests
{
    [Fact]
    public void StartsUnlocked()
    {
        var fresh = new FacingLockState();
        Assert.False(fresh.IsLocked);
        Assert.False(fresh.ReleaseIfInEvent(true));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void ToggleCapturesAndSuppressesEveryOtherDirection(int facing)
    {
        var state = new FacingLockState();
        Assert.True(state.Toggle(facing));
        Assert.True(state.IsLocked);
        Assert.Equal(facing, state.LockedFacing);
        for (int requested = FacingDirections.Up; requested <= FacingDirections.Left; requested++)
        {
            Assert.False(state.TryResolveFacing(requested, out int resolved));
            Assert.Equal(facing, resolved);
        }
        Assert.False(state.Toggle(FacingDirections.Left));
        Assert.False(state.IsLocked);
        Assert.True(state.TryResolveFacing(FacingDirections.Left, out int after));
        Assert.Equal(FacingDirections.Left, after);
    }

    [Fact]
    public void UnlockedAcceptsAndNormalizesRequests()
    {
        var state = new FacingLockState();
        for (int requested = FacingDirections.Up; requested <= FacingDirections.Left; requested++)
        {
            Assert.True(state.TryResolveFacing(requested, out int resolved));
            Assert.Equal(requested, resolved);
        }
        Assert.True(state.TryResolveFacing(4, out int high));
        Assert.Equal(FacingDirections.Down, high);
        Assert.True(state.TryResolveFacing(-1, out int low));
        Assert.Equal(FacingDirections.Down, low);
    }

    [Fact]
    public void EnableUpdatesTheHeldDirectionAndNormalizesInvalidValues()
    {
        var state = new FacingLockState();
        state.Enable(FacingDirections.Right);
        state.Enable(FacingDirections.Left);
        Assert.True(state.IsLocked);
        Assert.Equal(FacingDirections.Left, state.LockedFacing);
        Assert.False(state.TryResolveFacing(FacingDirections.Right, out int held));
        Assert.Equal(FacingDirections.Left, held);

        state.Enable(99);
        Assert.Equal(FacingDirections.Down, state.LockedFacing);

        state.Disable();
        Assert.False(state.IsLocked);
        Assert.True(state.TryResolveFacing(FacingDirections.Up, out int afterDisable));
        Assert.Equal(FacingDirections.Up, afterDisable);
    }

    [Fact]
    public void ResetClearsTheLockAndRestoresTheDefaultFacing()
    {
        var state = new FacingLockState();
        state.Enable(FacingDirections.Right);
        state.Reset();
        Assert.False(state.IsLocked);
        Assert.Equal(FacingDirections.Down, state.LockedFacing);
    }

    [Fact]
    public void EventsReleaseTheLockOnceAndKeepUnrelatedTicksLocked()
    {
        var inEvent = new FacingLockState();
        inEvent.Enable(FacingDirections.Right);
        Assert.True(inEvent.ReleaseIfInEvent(true));
        Assert.False(inEvent.IsLocked);
        Assert.True(inEvent.TryResolveFacing(FacingDirections.Up, out int afterEvent));
        Assert.Equal(FacingDirections.Up, afterEvent);
        Assert.False(inEvent.ReleaseIfInEvent(true));

        var outsideEvent = new FacingLockState();
        outsideEvent.Enable(FacingDirections.Left);
        Assert.False(outsideEvent.ReleaseIfInEvent(false));
        Assert.True(outsideEvent.IsLocked);
        Assert.False(outsideEvent.TryResolveFacing(FacingDirections.Right, out int held));
        Assert.Equal(FacingDirections.Left, held);
    }
}

public class FacingDirectionsTests
{
    [Fact]
    public void ValidatesAndNormalizesDirections()
    {
        Assert.True(FacingDirections.IsValid(FacingDirections.Up));
        Assert.True(FacingDirections.IsValid(FacingDirections.Right));
        Assert.True(FacingDirections.IsValid(FacingDirections.Down));
        Assert.True(FacingDirections.IsValid(FacingDirections.Left));
        Assert.False(FacingDirections.IsValid(-1));
        Assert.False(FacingDirections.IsValid(4));
        Assert.Equal(3, FacingDirections.Normalize(3));
        Assert.Equal(FacingDirections.Down, FacingDirections.Normalize(-4));
    }
}

public class FacingCommandsTests
{
    [Theory]
    [InlineData(new string[0], FacingCommand.Toggle)]
    [InlineData(new[] { "toggle" }, FacingCommand.Toggle)]
    [InlineData(new[] { "on" }, FacingCommand.Enable)]
    [InlineData(new[] { "off" }, FacingCommand.Disable)]
    [InlineData(new[] { "status" }, FacingCommand.Status)]
    [InlineData(new[] { "up" }, FacingCommand.EnableDirection)]
    [InlineData(new[] { "right" }, FacingCommand.EnableDirection)]
    [InlineData(new[] { "down" }, FacingCommand.EnableDirection)]
    [InlineData(new[] { "left" }, FacingCommand.EnableDirection)]
    [InlineData(new[] { " StAtUs " }, FacingCommand.Status)]
    [InlineData(new[] { " LeFt " }, FacingCommand.EnableDirection)]
    [InlineData(new[] { "bogus" }, FacingCommand.Invalid)]
    [InlineData(new[] { "on", "extra" }, FacingCommand.Enable)]
    public void ParsesCommandArguments(string[] args, FacingCommand expected) =>
        Assert.Equal(expected, FacingCommands.Parse(args));

    [Theory]
    [InlineData("up", true, FacingDirections.Up)]
    [InlineData("RIGHT", true, FacingDirections.Right)]
    [InlineData(" down ", true, FacingDirections.Down)]
    [InlineData("Left", true, FacingDirections.Left)]
    [InlineData("north", false, FacingDirections.Down)]
    public void ParsesDirectionTokens(string token, bool expected, int facing)
    {
        Assert.Equal(expected, FacingCommands.TryParseDirection(token, out int parsed));
        Assert.Equal(facing, parsed);
    }
}

public class FacingAnimationsTests
{
    [Theory]
    [InlineData(0, FacingDirections.Down, 0)]
    [InlineData(0, FacingDirections.Right, 8)]
    [InlineData(0, FacingDirections.Up, 16)]
    [InlineData(0, FacingDirections.Left, 24)]
    [InlineData(24, FacingDirections.Right, 8)]
    [InlineData(8, FacingDirections.Left, 24)]
    [InlineData(16, FacingDirections.Down, 0)]
    [InlineData(56, FacingDirections.Right, 40)]
    [InlineData(48, FacingDirections.Left, 56)]
    [InlineData(104, FacingDirections.Up, 112)]
    [InlineData(120, FacingDirections.Down, 96)]
    [InlineData(144, FacingDirections.Right, 136)]
    [InlineData(128, FacingDirections.Left, 152)]
    [InlineData(24, 99, 0)]
    [InlineData(168, FacingDirections.Right, 168)]
    [InlineData(64, FacingDirections.Right, 64)]
    [InlineData(999, FacingDirections.Right, 999)]
    public void MapsWalkRunAndCarryFramesOnly(int frame, int facing, int expected) =>
        Assert.Equal(expected, FacingAnimations.MapToFacing(frame, facing));
}

public class FacingHudTests
{
    [Fact]
    public void BadgeAndToggleMessageFollowTheSettings()
    {
        Assert.True(FacingHud.ShouldDrawBadge(true, true, true));
        Assert.False(FacingHud.ShouldDrawBadge(false, true, true));
        Assert.False(FacingHud.ShouldDrawBadge(true, false, true));
        Assert.False(FacingHud.ShouldDrawBadge(true, true, false));
        Assert.True(FacingHud.ShouldShowToggleMessage(true));
        Assert.False(FacingHud.ShouldShowToggleMessage(false));
    }

    [Theory]
    [InlineData(280, 1280, true, 112)]
    [InlineData(280, 1280, false, 16)]
    [InlineData(280, 1920, true, 16)]
    [InlineData(600, 1920, true, 112)]
    [InlineData(600, 1920, false, 16)]
    public void BadgeSitsBelowATopToolbarOnlyWhenItWouldBeCovered(int badgeWidth, int screenWidth, bool toolbarAtTop, int expectedY) =>
        Assert.Equal((16, expectedY), FacingHud.BadgePosition(badgeWidth, 80, screenWidth, toolbarAtTop, toolbarTop: 8, floorNumberRight: null, worldToUiScale: 1f));

    [Theory]
    [InlineData(1280, false, 1f, 80, 16)]
    [InlineData(1280, false, 2f, 152, 16)]
    [InlineData(1920, true, 1f, 80, 16)]
    [InlineData(1280, true, 1f, 16, 112)]
    [InlineData(1280, true, 1.5f, 16, 131)]
    public void BadgeSitsBesideAFloorNumberOrBelowItAndACoveringToolbar(
        int screenWidth,
        bool toolbarAtTop,
        float worldToUiScale,
        int expectedX,
        int expectedY) =>
        Assert.Equal((expectedX, expectedY), FacingHud.BadgePosition(280, 80, screenWidth, toolbarAtTop, toolbarTop: 8, floorNumberRight: 72, worldToUiScale));

    [Theory]
    [InlineData(1280, 142)]
    [InlineData(1440, 70)] // Moving right on the top row would put the badge under the toolbar.
    public void BadgeClearsBothTheMovementTutorialAndTheToolbar(int screenWidth, int tutorialTop)
    {
        Assert.Equal(
            (176, 112),
            FacingHud.BadgePosition(280, 80, screenWidth, toolbarAtTop: true, toolbarTop: 8, floorNumberRight: null, worldToUiScale: 1f,
                tutorialBounds: (0, tutorialTop, 168, 436)));
    }

    [Theory]
    [InlineData(-168, 16)]
    [InlineData(-152, 16)]
    [InlineData(-151, 25)]
    [InlineData(-100, 76)]
    [InlineData(0, 176)]
    public void BadgeClearsTheTutorialAcrossItsFullWidthWhileSliding(int tutorialX, int expectedX)
    {
        Assert.Equal(
            (expectedX, 112),
            FacingHud.BadgePosition(280, 80, 1280, toolbarAtTop: true, toolbarTop: 8, floorNumberRight: null, worldToUiScale: 1f,
                tutorialBounds: (tutorialX, 142, 168, 436)));
    }

    [Fact]
    public void BadgePlacementIsUnchangedWithoutATutorialCollision()
    {
        Assert.Equal(
            (16, 16),
            FacingHud.BadgePosition(280, 80, 1280, toolbarAtTop: false, toolbarTop: 8, floorNumberRight: null, worldToUiScale: 1f,
                tutorialBounds: (0, 142, 168, 436)));
    }
}

public class FacingTextTests
{
    private static string Render(IReadOnlyDictionary<string, string> table, string key, Dictionary<string, string>? tokens = null)
    {
        if (!table.TryGetValue(key, out string? template))
            return $"<missing:{key}>";
        tokens ??= new Dictionary<string, string>();
        return Regex.Replace(template, @"\{\{(\w+)\}\}", match =>
            tokens.TryGetValue(match.Groups[1].Value, out string? value)
                ? value
                : $"<missing-token:{match.Groups[1].Value}>");
    }

    [Fact]
    public void DefaultTranslationsContainEveryFacingKey()
    {
        var table = TestStrings.DefaultValues;
        foreach (string key in FacingText.TranslationKeys)
            Assert.True(table.ContainsKey(key), $"{key} is missing from default.json");
    }

    [Fact]
    public void TranslationKeysAndRenderingMatchTheFacingMessages()
    {
        var table = TestStrings.DefaultValues;
        Assert.Equal(FacingText.StatusLocked, FacingText.StatusKey(true));
        Assert.Equal(FacingText.StatusUnlocked, FacingText.StatusKey(false));
        Assert.Equal(FacingText.DirectionUp, FacingText.DirectionKey(FacingDirections.Up));
        Assert.Equal(FacingText.DirectionRight, FacingText.DirectionKey(FacingDirections.Right));
        Assert.Equal(FacingText.DirectionDown, FacingText.DirectionKey(FacingDirections.Down));
        Assert.Equal(FacingText.DirectionLeft, FacingText.DirectionKey(FacingDirections.Left));
        Assert.Equal(FacingText.DirectionDown, FacingText.DirectionKey(9));

        Assert.Equal("up", Render(table, FacingText.DirectionUp));
        Assert.Equal("right", Render(table, FacingText.DirectionRight));
        Assert.Equal("down", Render(table, FacingText.DirectionDown));
        Assert.Equal("left", Render(table, FacingText.DirectionLeft));
        foreach (string direction in new[] { "up", "right", "down", "left" })
        {
            Assert.Equal($"Facing locked: {direction}", Render(
                table,
                FacingText.StatusKey(true),
                new Dictionary<string, string> { ["direction"] = direction }));
        }
        Assert.Equal("Facing unlocked", Render(table, FacingText.StatusKey(false)));
        Assert.Equal("Load a save first.", Render(table, FacingText.CommandLoadFirst));
        Assert.Equal(
            "Usage: lockfacing [on|off|toggle|status|up|right|down|left]",
            Render(table, FacingText.CommandUsage));
        Assert.Equal(
            "Facing locked: right (player facing: down)",
            Render(table, FacingText.CommandStatus, new Dictionary<string, string> { ["status"] = "Facing locked: right", ["facing"] = "down" }));

        var tokens = new Dictionary<string, string> { ["direction"] = "down", ["status"] = "Facing locked: down", ["facing"] = "up" };
        foreach (string key in FacingText.TranslationKeys)
        {
            string rendered = Render(table, key, tokens);
            Assert.DoesNotContain("{{", rendered, StringComparison.Ordinal);
            Assert.False(string.IsNullOrWhiteSpace(rendered), key);
        }
    }
}
