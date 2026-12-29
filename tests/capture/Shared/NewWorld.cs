using System;
using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Menus;

namespace StardewQol.CaptureShared;

/// <summary>Makes the scripted Xvfb capture window fill a 1600x900 display, and checks that it does.</summary>
internal static class CaptureDisplay
{
    /// <summary>Sizes the game window from inside the game: on a busy machine the capture script's resize can land before the game is ready, which keeps a 1280px back buffer.</summary>
    public static void Fill()
    {
        if (Environment.GetEnvironmentVariable("SQ_CAPTURE_XVFB") != "1")
            return;
        Game1.options.setWindowedOption("Windowed");
        Game1.game1.SetWindowSize(1600, 900);
        Game1.game1.Window.Position = Point.Zero;
    }

    public static void ValidateScreenshot()
    {
        if (Environment.GetEnvironmentVariable("SQ_CAPTURE_XVFB") != "1")
            return;
        var display = Game1.graphics.GraphicsDevice.PresentationParameters;
        if (display.BackBufferWidth != 1600 || display.BackBufferHeight != 900)
            throw new InvalidOperationException($"back buffer is {display.BackBufferWidth}x{display.BackBufferHeight}, expected 1600x900");
        Rectangle bounds = Game1.game1.Window.ClientBounds;
        if (bounds != new Rectangle(0, 0, 1600, 900))
            throw new InvalidOperationException($"game window does not fill the capture display: {bounds}");
    }
}

/// <summary>Creates a fresh single-player or co-op world from the title screen, so no save file is ever needed.</summary>
internal static class NewWorld
{
    /// <summary>Fills in an invented character and starts a new game; false while the title screen is not up.</summary>
    public static bool TryCreate(bool coop)
    {
        if (Game1.activeClickableMenu is not TitleMenu title || Context.IsWorldReady)
            return false;

        Game1.player.Name = Game1.player.displayName = "Ada";
        Game1.player.farmName.Value = "Juniper";
        Game1.player.favoriteThing.Value = "Tea";
        Game1.player.isCustomized.Value = true;
        // The on-screen button hints are first-visit mail flags; marking them seen keeps them out of the frame.
        Game1.player.mailReceived.Add("button_tut_1");
        Game1.player.mailReceived.Add("button_tut_2");
        Game1.whichFarm = 0;
        Game1.startingGameSeed = 424242UL;
        if (coop)
        {
            Game1.multiplayerMode = 2;
            Game1.startingCabins = 1;
        }

        title.createdNewCharacter(skipIntro: true);
        // The new game would otherwise write a save slot on its first night.
        Game1.saveOnNewDay = false;
        return true;
    }
}
