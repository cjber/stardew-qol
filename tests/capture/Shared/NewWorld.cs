using StardewModdingAPI;
using StardewValley;
using StardewValley.Menus;

namespace StardewQol.CaptureShared;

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
