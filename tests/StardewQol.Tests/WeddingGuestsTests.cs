using System;
using System.Linq;
using StardewQol.Core;
using Xunit;

public class WeddingGuestSeatingTests
{
    private static readonly WeddingGuestSeat First = WeddingGuestSeating.Seats[0];
    private static readonly WeddingGuestSeat Second = WeddingGuestSeating.Seats[1];

    [Fact]
    public void VillagerWeddingSeatsEveryOtherOnlinePlayer()
    {
        var plan = WeddingGuestSeating.Assign(new long[] { 30, 10, 20 }, marryingPlayerId: 10, spousePlayerId: null);

        Assert.Equal(new[] { (20L, First), (30L, Second) }, plan);
    }

    [Fact]
    public void PlayerWeddingLeavesBothSpousesOut()
    {
        var plan = WeddingGuestSeating.Assign(new long[] { 1, 2, 3 }, marryingPlayerId: 1, spousePlayerId: 2);

        Assert.Equal(new[] { (3L, First) }, plan);
    }

    [Fact]
    public void SoloWeddingHasNoGuests()
    {
        Assert.Empty(WeddingGuestSeating.Assign(new long[] { 5 }, 5, null));
    }

    [Fact]
    public void SeatingIsTheSameWhateverOrderPlayersAreListed()
    {
        var a = WeddingGuestSeating.Assign(new long[] { 9, 4, 7, 1 }, 1, null);
        var b = WeddingGuestSeating.Assign(new long[] { 1, 7, 9, 4, 4 }, 1, null);

        Assert.Equal(a, b);
    }

    [Fact]
    public void GuestsBeyondTheSeatsStandInTheBackRow()
    {
        int seats = WeddingGuestSeating.Seats.Count;
        var plan = WeddingGuestSeating.Assign(Enumerable.Range(0, seats + 3).Select(i => (long)i), 0, null);

        Assert.Equal(seats + 2, plan.Count);
        Assert.Equal(WeddingGuestSeating.OverflowStart, plan[seats].Seat);
        Assert.Equal(WeddingGuestSeating.OverflowStart with { X = WeddingGuestSeating.OverflowStart.X + 1 }, plan[seats + 1].Seat);
    }

    [Fact]
    public void NoTwoGuestsShareATile()
    {
        var plan = WeddingGuestSeating.Assign(Enumerable.Range(0, 20).Select(i => (long)i), 0, null);

        Assert.Equal(plan.Count, plan.Select(p => (p.Seat.X, p.Seat.Y)).Distinct().Count());
    }

    [Theory]
    [InlineData(1L, false)]
    [InlineData(2L, false)]
    [InlineData(3L, true)]
    public void IsGuestExcludesTheCouple(long player, bool expected)
    {
        Assert.Equal(expected, WeddingGuestSeating.IsGuest(player, 1, 2));
    }
}

public class WeddingGuestScriptTests
{
    // Shape of the game's default wedding script (1.6.15), shortened.
    private const string Vanilla =
        "sweet/-1000 -100/farmer 27 63 2 Lewis 27 64 2 otherFarmers 29 69 0[SetupContextualWeddingAttendees]"
        + "/changeLocation Town/specificTemporarySprite wedding/viewport 27 64 true/pause 4000"
        + "/specificTemporarySprite wed/[ContextualWeddingCelebrations]move Lewis 0 3 3 true/pause 4000/end wedding";

    [Fact]
    public void SeatsGuestsRightAfterMovingToTown()
    {
        string[] fields = WeddingGuestScript.Patch(Vanilla).Split('/');

        int town = Array.IndexOf(fields, "changeLocation Town");
        Assert.Equal(WeddingGuestScript.SeatCommand, fields[town + 1]);
    }

    [Fact]
    public void CheersWhereVillagersCelebrate()
    {
        string patched = WeddingGuestScript.Patch(Vanilla);

        Assert.Contains("[ContextualWeddingCelebrations]" + WeddingGuestScript.CheerCommand + "/move Lewis 0 3 3 true", patched);
    }

    [Fact]
    public void KeepsEveryOriginalCommand()
    {
        string patched = WeddingGuestScript.Patch(Vanilla)
            .Replace(WeddingGuestScript.CheerCommand + "/", "")
            .Replace("/" + WeddingGuestScript.SeatCommand, "");

        Assert.Equal(Vanilla, patched);
    }

    [Fact]
    public void PatchingTwiceChangesNothing()
    {
        string once = WeddingGuestScript.Patch(Vanilla);

        Assert.Equal(once, WeddingGuestScript.Patch(once));
    }

    [Fact]
    public void ScriptWithoutLocationChangeSeatsAtFirstCommand()
    {
        string patched = WeddingGuestScript.Patch("sweet/27 64/farmer 27 63 2/pause 100/end");

        Assert.Equal("sweet/27 64/farmer 27 63 2/" + WeddingGuestScript.SeatCommand + "/pause 100/end", patched);
    }

    [Fact]
    public void ScriptWithoutCelebrationTokenGetsNoCheer()
    {
        string patched = WeddingGuestScript.Patch("sweet/27 64/farmer 27 63 2/pause 100/end");

        Assert.DoesNotContain(WeddingGuestScript.CheerCommand, patched);
    }

    [Theory]
    [InlineData("")]
    [InlineData("sweet/27 64")]
    public void LeavesMalformedScriptsAlone(string script)
    {
        Assert.Equal(script, WeddingGuestScript.Patch(script));
    }

    [Fact]
    public void ScriptWithOnlyASeatCommandStillGetsACheer()
    {
        string script = "sweet/-1000 -100/farmer 27 63 2/" + WeddingGuestScript.SeatCommand
            + "/changeLocation Town/[ContextualWeddingCelebrations]move Lewis 0 3 3/end";

        string patched = WeddingGuestScript.Patch(script);

        Assert.Equal(1, Count(patched, WeddingGuestScript.SeatCommand));
        Assert.Equal(1, Count(patched, WeddingGuestScript.CheerCommand));
        Assert.Contains(WeddingGuestScript.CelebrationToken + WeddingGuestScript.CheerCommand + "/move Lewis", patched);
    }

    [Fact]
    public void ScriptWithOnlyACheerCommandStillGetsASeat()
    {
        string script = "sweet/-1000 -100/farmer 27 63 2/changeLocation Town/"
            + WeddingGuestScript.CelebrationToken + WeddingGuestScript.CheerCommand + "/move Lewis 0 3 3/end";

        string patched = WeddingGuestScript.Patch(script);

        Assert.Equal(1, Count(patched, WeddingGuestScript.SeatCommand));
        Assert.Equal(1, Count(patched, WeddingGuestScript.CheerCommand));
        Assert.Contains("changeLocation Town/" + WeddingGuestScript.SeatCommand + "/", patched);
    }

    [Fact]
    public void CelebrationAtTheEndAddsCheerWithoutATrailingSlash()
    {
        string script = "sweet/-1000 -100/farmer 27 63 2/changeLocation Town/pause 100/" + WeddingGuestScript.CelebrationToken;

        string patched = WeddingGuestScript.Patch(script);

        Assert.EndsWith(WeddingGuestScript.CelebrationToken + WeddingGuestScript.CheerCommand, patched);
        Assert.DoesNotContain(WeddingGuestScript.CheerCommand + "/", patched);
    }

    [Fact]
    public void EveryCelebrationTokenGetsACheer()
    {
        string script = "sweet/-1000 -100/farmer 27 63 2/changeLocation Town/"
            + WeddingGuestScript.CelebrationToken + "move Lewis 0 3 3/"
            + WeddingGuestScript.CelebrationToken + "end wedding";

        string patched = WeddingGuestScript.Patch(script);

        Assert.Equal(2, Count(patched, WeddingGuestScript.CheerCommand));
        Assert.Contains(WeddingGuestScript.CelebrationToken + WeddingGuestScript.CheerCommand + "/move Lewis", patched);
        Assert.Contains(WeddingGuestScript.CelebrationToken + WeddingGuestScript.CheerCommand + "/end wedding", patched);
    }

    private static int Count(string text, string value)
    {
        int count = 0;
        for (int index = text.IndexOf(value, StringComparison.Ordinal); index >= 0;
             index = text.IndexOf(value, index + value.Length, StringComparison.Ordinal))
            count++;
        return count;
    }
}

public class WeddingGuestsTextTests
{
    [Fact]
    public void DefaultFileDefinesEveryWeddingKey()
    {
        foreach (string key in WeddingGuestsText.TranslationKeys.Concat(new[] { "gmcm.section.wedding" }))
            Assert.True(TestStrings.DefaultValues.ContainsKey(key), $"{key} is missing from default.json");
    }

    [Fact]
    public void WeddingKeysUseTheWeddingPrefix()
    {
        Assert.All(WeddingGuestsText.TranslationKeys, key => Assert.StartsWith("wedding.", key));
    }

    [Fact]
    public void DefaultsAreOn()
    {
        Assert.True(ConfigDefaults.WeddingGuestsEnabled);
        Assert.True(ConfigDefaults.WeddingGuestsCheer);
    }
}
