namespace StardewQol.Core;

/// <summary>The game state that decides whether the mod's keys and item use can run.</summary>
public readonly record struct InteractionState(
    bool WorldReady,
    bool PlayerFree,
    bool PlayerLoaded,
    bool ChatActive,
    bool EventUp,
    bool MenuOpen,
    bool MinigameActive);

public static class InteractionRules
{
    public static bool CanInteract(InteractionState state) =>
        state.WorldReady
        && state.PlayerFree
        && state.PlayerLoaded
        && !state.ChatActive
        && !state.EventUp
        && !state.MenuOpen
        && !state.MinigameActive;

    public static bool ShouldOpenAlmanac(InteractionState state, bool keyJustPressed) =>
        keyJustPressed && CanInteract(state);

    public static bool ShouldCopySeed(InteractionState state, bool keyJustPressed) =>
        keyJustPressed && CanInteract(state);

    public static bool ShouldUseAlmanac(
        InteractionState state,
        bool actionButtonPressed,
        string? activeItemId,
        string almanacItemId) =>
        actionButtonPressed
        && CanInteract(state)
        && string.Equals(activeItemId, almanacItemId, System.StringComparison.Ordinal);
}
