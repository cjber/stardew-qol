using HarmonyLib;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewQol.Core;
using StardewValley;

namespace StardewQol;

/// <summary>The toggle that holds the local farmer's facing direction while walking.</summary>
internal sealed class FacingFeature
{
    private readonly ModEntry mod;
    private readonly FacingLockState state = new();

    public FacingFeature(ModEntry mod)
    {
        this.mod = mod;
    }

    private FacingLockConfig Config => mod.Config.FacingLock;

    internal void Register(Harmony harmony)
    {
        FacingPatch.State = state;

        // SMAPI has no event that vetoes a facing property write, redirects faceDirection calls or
        // remaps FarmerSprite.animate frames, so these prefixes hold the local player's facing and
        // walk frames while locked.
        var prefix = new HarmonyMethod(AccessTools.Method(typeof(FacingPatch), nameof(FacingPatch.Prefix)));
        harmony.Patch(
            original: AccessTools.PropertySetter(typeof(Farmer), nameof(Farmer.FacingDirection)),
            prefix: prefix);
        harmony.Patch(
            original: AccessTools.PropertySetter(typeof(Character), nameof(Character.FacingDirection)),
            prefix: prefix);
        harmony.Patch(
            original: AccessTools.Method(typeof(Character), nameof(Character.faceDirection), new[] { typeof(int) }),
            prefix: new HarmonyMethod(AccessTools.Method(typeof(FacingPatch), nameof(FacingPatch.FaceDirectionPrefix))));
        harmony.Patch(
            original: AccessTools.Method(typeof(FarmerSprite), nameof(FarmerSprite.animate), new[] { typeof(int), typeof(GameTime) }),
            prefix: new HarmonyMethod(AccessTools.Method(typeof(FacingPatch), nameof(FacingPatch.AnimatePrefix))));
    }

    internal void RegisterEvents()
    {
        var helper = mod.Helper;
        helper.Events.Input.ButtonPressed += OnButtonPressed;
        helper.Events.GameLoop.SaveLoaded += (_, _) => state.Reset();
        helper.Events.GameLoop.DayStarted += (_, _) => state.Reset();
        helper.Events.GameLoop.ReturnedToTitle += (_, _) => state.Reset();
        helper.Events.GameLoop.UpdateTicking += OnUpdateTicking;
        helper.Events.Display.RenderingHud += OnRenderingHud;
        helper.ConsoleCommands.Add(
            "lockfacing",
            "Toggle or set the facing-direction lock. Usage: lockfacing [on|off|toggle|status|up|right|down|left]",
            OnCommand);
    }

    internal void OnEnabledChanged()
    {
        if (!Config.Enabled)
            state.Reset();
    }

    private void OnButtonPressed(object? sender, ButtonPressedEventArgs e)
    {
        if (!Config.Enabled || !Context.IsWorldReady || !Context.IsPlayerFree || Game1.player is null)
            return;

        bool isToggleKey = Config.ToggleKey != SButton.None && e.Button == Config.ToggleKey;
        bool isControllerKey = Config.ControllerToggleKey != SButton.None && e.Button == Config.ControllerToggleKey;
        if (!isToggleKey && !isControllerKey)
            return;

        ToggleLock();
        mod.Helper.Input.Suppress(e.Button);
    }

    private void OnCommand(string command, string[] args)
    {
        if (!Config.Enabled)
        {
            mod.Monitor.Log(mod.T("feature.disabled", new { feature = mod.T("feature.facing") }), LogLevel.Warn);
            return;
        }
        if (!Context.IsWorldReady || Game1.player is null)
        {
            mod.Monitor.Log(mod.T(FacingText.CommandLoadFirst), LogLevel.Warn);
            return;
        }

        switch (FacingCommands.Parse(args))
        {
            case FacingCommand.Enable:
                state.Enable(Game1.player.FacingDirection);
                break;
            case FacingCommand.Disable:
                state.Disable();
                break;
            case FacingCommand.Toggle:
                state.Toggle(Game1.player.FacingDirection);
                break;
            case FacingCommand.EnableDirection:
                if (!FacingCommands.TryParseDirection(args[0], out int direction))
                {
                    mod.Monitor.Log(mod.T(FacingText.CommandUsage), LogLevel.Warn);
                    return;
                }
                state.Enable(direction);
                break;
            case FacingCommand.Status:
                LogStatus();
                return;
            default:
                mod.Monitor.Log(mod.T(FacingText.CommandUsage), LogLevel.Warn);
                return;
        }

        LogStatus();
    }

    private void LogStatus()
    {
        string status = StatusMessage();
        string facing = mod.T(FacingText.DirectionKey(Game1.player.FacingDirection));
        mod.Monitor.Log(mod.T(FacingText.CommandStatus, new { status, facing }), LogLevel.Info);
    }

    private string StatusMessage()
    {
        string key = FacingText.StatusKey(state.IsLocked);
        return state.IsLocked
            ? mod.T(key, new { direction = mod.T(FacingText.DirectionKey(state.LockedFacing)) })
            : mod.T(key);
    }

    private void ToggleLock()
    {
        state.Toggle(Game1.player.FacingDirection);
        LogStatus();
        if (FacingHud.ShouldShowToggleMessage(Config.ShowHudMessages))
            Game1.addHUDMessage(new HUDMessage(StatusMessage()));
    }

    private void OnUpdateTicking(object? sender, UpdateTickingEventArgs e)
    {
        if (!Config.Enabled || !Context.IsWorldReady)
            return;
        state.ReleaseIfInEvent(Game1.eventUp);
    }

    private void OnRenderingHud(object? sender, RenderingHudEventArgs e)
    {
        if (!Config.Enabled || !FacingHud.ShouldDrawBadge(Config.ShowIndicator, state.IsLocked, Context.IsWorldReady) || Game1.player is null)
            return;

        string text = StatusMessage();
        SpriteFont font = Game1.smallFont;
        Vector2 textSize = font.MeasureString(text);
        Vector2 position = new(24f, 24f);
        Rectangle background = new((int)position.X - 10, (int)position.Y - 8, (int)textSize.X + 24, (int)textSize.Y + 16);

        e.SpriteBatch.Draw(Game1.staminaRect, background, new Color(18, 34, 28, 200));
        e.SpriteBatch.Draw(Game1.staminaRect, new Rectangle(background.X, background.Y, 4, background.Height), new Color(245, 196, 81));
        e.SpriteBatch.DrawString(font, text, position + new Vector2(2f, 2f), Color.Black);
        e.SpriteBatch.DrawString(font, text, position, new Color(250, 244, 220));
    }
}

internal static class FacingPatch
{
    internal static FacingLockState? State;

    public static bool Prefix(Character __instance)
    {
        return State is not { IsLocked: true } || !ReferenceEquals(__instance, Game1.player);
    }

    public static void FaceDirectionPrefix(Character __instance, ref int direction)
    {
        if (State is not { IsLocked: true } state || !ReferenceEquals(__instance, Game1.player))
            return;
        if (!FacingDirections.IsValid(direction))
            return;

        state.TryResolveFacing(direction, out int resolved);
        direction = resolved;
    }

    public static void AnimatePrefix(FarmerSprite __instance, ref int whichAnimation)
    {
        if (State is not { IsLocked: true } || Game1.player is null)
            return;
        if (!ReferenceEquals(__instance, Game1.player.FarmerSprite))
            return;

        whichAnimation = FacingAnimations.MapToFacing(whichAnimation, State.LockedFacing);
    }
}
