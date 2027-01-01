using System;
using HarmonyLib;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewModdingAPI.Utilities;
using StardewQol.Core;
using StardewValley;
using StardewValley.BellsAndWhistles;
using StardewValley.Locations;
using StardewValley.Menus;

namespace StardewQol;

/// <summary>The toggle that holds the local farmer's facing direction while walking.</summary>
internal sealed class FacingFeature
{
    private readonly ModEntry mod;
    private readonly PerScreen<FacingLockState> state = new(() => new FacingLockState());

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
        helper.Events.GameLoop.SaveLoaded += (_, _) => state.Value.Reset();
        helper.Events.GameLoop.DayStarted += (_, _) => state.Value.Reset();
        helper.Events.GameLoop.ReturnedToTitle += (_, _) => state.Value.Reset();
        helper.Events.GameLoop.UpdateTicking += OnUpdateTicking;
        helper.Events.Display.RenderingHud += OnRenderingHud;
        helper.ConsoleCommands.Add(
            "lockfacing",
            mod.T(FacingText.CommandDescription),
            OnCommand);
    }

    internal void OnEnabledChanged()
    {
        if (!Config.Enabled)
            state.ResetAllScreens();
    }

    /// <summary>Turns the local farmer to <paramref name="direction"/> and locks their facing to it.</summary>
    internal void LockDirection(int direction)
    {
        FacingLockState current = state.Value;
        // A lock already held would veto the turn.
        current.Disable();
        // faceDirection replaces the current animation, which would cut off eating or a tool swing before it finishes.
        if (Game1.player.CanMove)
            Game1.player.faceDirection(direction);
        else
            Game1.player.FacingDirection = direction;
        current.Enable(direction);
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
                state.Value.Enable(Game1.player.FacingDirection);
                break;
            case FacingCommand.Disable:
                state.Value.Disable();
                break;
            case FacingCommand.Toggle:
                state.Value.Toggle(Game1.player.FacingDirection);
                break;
            case FacingCommand.EnableDirection:
                if (!FacingCommands.TryParseDirection(args[0], out int direction))
                {
                    mod.Monitor.Log(mod.T(FacingText.CommandUsage), LogLevel.Warn);
                    return;
                }
                LockDirection(direction);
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
        FacingLockState current = state.Value;
        string key = FacingText.StatusKey(current.IsLocked);
        return current.IsLocked
            ? mod.T(key, new { direction = mod.T(FacingText.DirectionKey(current.LockedFacing)) })
            : mod.T(key);
    }

    private void ToggleLock()
    {
        state.Value.Toggle(Game1.player.FacingDirection);
        LogStatus();
        if (FacingHud.ShouldShowToggleMessage(Config.ShowHudMessages))
            Game1.addHUDMessage(new HUDMessage(StatusMessage()) { noIcon = true });
    }

    private void OnUpdateTicking(object? sender, UpdateTickingEventArgs e)
    {
        if (!Config.Enabled || !Context.IsWorldReady)
            return;
        state.Value.ReleaseIfInEvent(Game1.eventUp);
    }

    private void OnRenderingHud(object? sender, RenderingHudEventArgs e)
    {
        FacingLockState current = state.Value;
        if (!Config.Enabled || !FacingHud.ShouldDrawBadge(Config.ShowIndicator, current.IsLocked, Context.IsWorldReady) || Game1.player is null)
            return;

        string text = StatusMessage();
        SpriteFont font = Game1.smallFont;
        Vector2 textSize = font.MeasureString(text);
        Rectangle arrow = ArrowSprites[current.LockedFacing & 3];
        const float arrowScale = 2f;
        const int pad = 20;
        int arrowWidth = (int)(arrow.Width * arrowScale);
        int height = (int)Math.Max(textSize.Y, arrow.Height * arrowScale) + pad * 2;
        int width = pad * 2 + arrowWidth + 12 + (int)textSize.X;
        (int x, int y) = FacingHud.BadgePosition(
            width,
            height,
            Game1.uiViewport.Width,
            ToolbarIsAtTop(),
            Utility.makeSafeMarginY(8),
            FloorNumberRight(),
            Game1.options.zoomLevel / Game1.options.uiScale,
            TutorialBounds());

        // The same parchment box vanilla uses for tooltips, with the held direction as a vanilla arrow.
        IClickableMenu.drawTextureBox(e.SpriteBatch, Game1.menuTexture, new Rectangle(0, 256, 60, 60), x, y, width, height, Color.White);
        e.SpriteBatch.Draw(Game1.mouseCursors, new Vector2(x + pad, y + (height - arrow.Height * arrowScale) / 2f), arrow, Color.White, 0f, Vector2.Zero, arrowScale, SpriteEffects.None, 1f);
        Utility.drawTextWithShadow(e.SpriteBatch, text, font, new Vector2(x + pad + arrowWidth + 12, y + (height - textSize.Y) / 2f), Game1.textColor);
    }

    /// <summary>
    /// Whether vanilla's Toolbar.draw puts the toolbar at the top this frame. The toolbar only stores its position while
    /// drawing, after this badge, so reading it back would lag a frame behind each time it changes sides.
    /// </summary>
    private static bool ToolbarIsAtTop() =>
        !Game1.options.pinToolbarToggle
        && Game1.GlobalToLocal(Game1.viewport, Game1.player.StandingPixel.ToVector2()).Y > Game1.viewport.Height / 2 + 64;

    /// <summary>
    /// The bounds in UI pixels of the active movement tutorial, or null when none is drawn. The bounds come from the
    /// base menu fields because ButtonTutorialMenu hides width and height with the unscaled sprite constants.
    /// </summary>
    private static (int X, int Y, int Width, int Height)? TutorialBounds()
    {
        foreach (IClickableMenu menu in Game1.onScreenMenus)
        {
            if (menu is ButtonTutorialMenu && !menu.destroy)
                return (menu.xPositionOnScreen, menu.yPositionOnScreen, menu.width, menu.height);
        }
        return null;
    }

    /// <summary>
    /// The right edge, in world pixels, of the floor number vanilla draws at the top left, or null when it draws none.
    /// The number's box ends 32 px past its text width; on infested floors a pulsing monster icon ends 36 px further.
    /// </summary>
    private static int? FloorNumberRight() =>
        Game1.currentLocation switch
        {
            MineShaft mine when !mine.isSideBranch() =>
                SpriteText.getWidthOfString((mine.getMineArea() == MineShaft.desertArea ? mine.mineLevel - MineShaft.bottomOfMineLevel : mine.mineLevel).ToString())
                + (mine.mustKillAllMonstersToAdvance() ? 68 : 32),
            VolcanoDungeon volcano when volcano.level.Value > 0 => SpriteText.getWidthOfString(volcano.level.Value.ToString()) + 32,
            _ => null
        };

    /// <summary>Vanilla arrow sprites in <see cref="Game1.mouseCursors"/>, indexed by facing direction (up, right, down, left).</summary>
    private static readonly Rectangle[] ArrowSprites =
    {
        new(421, 459, 11, 12),
        new(365, 495, 12, 11),
        new(421, 472, 11, 12),
        new(352, 495, 12, 11)
    };
}

internal static class FacingPatch
{
    internal static PerScreen<FacingLockState>? State;

    public static bool Prefix(Character __instance)
    {
        return State?.Value is not { IsLocked: true } || !ReferenceEquals(__instance, Game1.player);
    }

    public static void FaceDirectionPrefix(Character __instance, ref int direction)
    {
        if (State?.Value is not { IsLocked: true } state || !ReferenceEquals(__instance, Game1.player))
            return;
        if (!FacingDirections.IsValid(direction))
            return;

        state.TryResolveFacing(direction, out int resolved);
        direction = resolved;
    }

    public static void AnimatePrefix(FarmerSprite __instance, ref int whichAnimation)
    {
        if (State?.Value is not { IsLocked: true } state || Game1.player is null)
            return;
        if (!ReferenceEquals(__instance, Game1.player.FarmerSprite))
            return;

        whichAnimation = FacingAnimations.MapToFacing(whichAnimation, state.LockedFacing);
    }
}
