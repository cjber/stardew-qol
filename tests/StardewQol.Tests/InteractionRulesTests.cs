using StardewQol.Core;
using Xunit;

public class InteractionRulesTests
{
    private static readonly InteractionState Free = new(
        WorldReady: true,
        PlayerFree: true,
        PlayerLoaded: true,
        ChatActive: false,
        EventUp: false,
        MenuOpen: false,
        MinigameActive: false);

    public static TheoryData<InteractionState> BlockedStates => new()
    {
        Free with { WorldReady = false },
        Free with { PlayerFree = false },
        Free with { PlayerLoaded = false },
        Free with { ChatActive = true },
        Free with { EventUp = true },
        Free with { MenuOpen = true },
        Free with { MinigameActive = true },
    };

    [Fact]
    public void FreePlayerCanOpenCopyAndUseTheAlmanac()
    {
        Assert.True(InteractionRules.ShouldOpenAlmanac(Free, keyJustPressed: true));
        Assert.True(InteractionRules.ShouldCopySeed(Free, keyJustPressed: true));
        Assert.True(InteractionRules.ShouldUseAlmanac(Free, actionButtonPressed: true, AlmanacData.QualifiedItemId, AlmanacData.QualifiedItemId));
    }

    [Fact]
    public void ReleasedKeysAndOtherItemsDoNothing()
    {
        Assert.False(InteractionRules.ShouldOpenAlmanac(Free, keyJustPressed: false));
        Assert.False(InteractionRules.ShouldCopySeed(Free, keyJustPressed: false));
        Assert.False(InteractionRules.ShouldUseAlmanac(Free, actionButtonPressed: false, AlmanacData.QualifiedItemId, AlmanacData.QualifiedItemId));
        Assert.False(InteractionRules.ShouldUseAlmanac(Free, actionButtonPressed: true, "(O)388", AlmanacData.QualifiedItemId));
        Assert.False(InteractionRules.ShouldUseAlmanac(Free, actionButtonPressed: true, null, AlmanacData.QualifiedItemId));
    }

    [Theory]
    [MemberData(nameof(BlockedStates))]
    public void ChatEventsMenusMinigamesAndMissingPlayersBlockEverything(InteractionState state)
    {
        Assert.False(InteractionRules.CanInteract(state));
        Assert.False(InteractionRules.ShouldOpenAlmanac(state, keyJustPressed: true));
        Assert.False(InteractionRules.ShouldCopySeed(state, keyJustPressed: true));
        Assert.False(InteractionRules.ShouldUseAlmanac(state, actionButtonPressed: true, AlmanacData.QualifiedItemId, AlmanacData.QualifiedItemId));
    }
}
