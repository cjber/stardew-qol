# Homestead Helper

Adds dated reminders, a lock for the farmer's facing direction, a World Almanac with your world seed and farm options, a Spirit's Eve candy hunt, seats for co-op players at weddings, and a scanner for obsolete mods to Stardew Valley.

For Stardew Valley 1.6.15 with SMAPI 4.5.2 or later.

![The farmer hands a villager the treat they wished for on the town square at dusk, with the candy hunt panel above](https://raw.githubusercontent.com/cjber/stardew-qol/main/docs/screenshots/candy-lead.png)

Trick-or-Treat Candy Hunt: find each villager the treat they wish for before the clock runs out.

## Reminders

Press F7 to open the reminders menu. Type a note, pick a season, day and year, choose how often it repeats, and press Add. Reminders show once on the date or repeat every set number of days, every week, every season or every year. They pop up as a message box at the start of the day once you can move, show at most once per day, and are saved with your farm. In multiplayer each player keeps their own.

![A reminder appears as a message box in Cindersap Forest](https://raw.githubusercontent.com/cjber/stardew-qol/main/docs/screenshots/reminder-popup.png)

A reminder appears in Cindersap Forest at 10:20 am.

![The reminders menu lists four upcoming reminders](https://raw.githubusercontent.com/cjber/stardew-qol/main/docs/screenshots/reminders-menu.png)

The reminders menu lists upcoming reminders by their next date, and the red X deletes one.

The console commands are `reminder_add`, `reminder_list`, `reminder_remove` and `reminder_menu`. For example, `reminder_add fall 16 every 112 Stardew Valley Fair: bring 9 items`.

## Facing lock

Press F8 to lock your current facing direction and press it again to release it. On a controller, click the left stick. Walking, tools and interaction keep the locked facing while the badge at the top left shows the held direction. The lock releases during events and resets each morning, and applies to your own player only in multiplayer.

![The farmer stands in a crop aisle with facing locked up](https://raw.githubusercontent.com/cjber/stardew-qol/main/docs/screenshots/facing-lock.png)

The farmer stands in the aisle between two crop fields with facing locked up, so tools keep aiming at the row above.

The console command is `lockfacing` with `on`, `off`, `toggle`, `status`, `up`, `right`, `down` or `left`.

## World Almanac

![The World Almanac page on a farm](https://raw.githubusercontent.com/cjber/stardew-qol/main/docs/screenshots/world-almanac.png)

The World Almanac shows the farm name, world seed, Community Center bundles, year 1 guarantee, mine rewards, farm monsters, profit margin, starting cabins, cabin layout and legacy randomization on one page.

Press F6 to open the World Almanac page. The World Almanac recipe (5 Wood, 5 Fiber) is taught when a save loads; hold the book and use it to read the page. Press F9 to copy the seed to the clipboard. The seed also appears as a message when a save loads. The console command `world_info` prints the same details.

The game forgets the bundle type, the year 1 guarantee, starting cabins and cabin layout after a farm is created. Homestead Helper records them when you create a new farm with the mod installed. On older saves they show as "Not recorded", except bundles, which are detected from your save.

## Trick-or-Treat Candy Hunt

On Spirit's Eve (Fall 27), walk into Pelican Town between 9:00 AM and 11:00 PM to start a candy hunt. Ten candies are hidden around town, two of them cursed. Find 6 sweet candies within 3 minutes, hand villagers the candy they wish for, and avoid Cursed Candy, which costs points and slows you down. Reaching the goal starts the Great Pumpkin finale: find the hidden Golden Pumpkin in 45 seconds for bonus points. Your score decides the prize, from a Golden Pumpkin and 250g up to Magic Rock Candy and 650g.

![The candy hunt HUD in Pelican Town](https://raw.githubusercontent.com/cjber/stardew-qol/main/docs/screenshots/candy-hunt-hud.png)

The hunt HUD shows candy found, score, the countdown and the villagers' wishes.

![A villager asks for a candy](https://raw.githubusercontent.com/cjber/stardew-qol/main/docs/screenshots/candy-villager-wish.png)

Hand a villager the candy they wished for to earn points and friendship.

![The Great Pumpkin finale](https://raw.githubusercontent.com/cjber/stardew-qol/main/docs/screenshots/candy-finale.png)

The finale gives a direction hint to the Golden Pumpkin.

In co-op the host runs the hunt, farmhands in town take part, and everyone still in town when the hunt is won gets the prize. With a shared wallet the gold is paid once for the team.

The host can run `trick_or_treat_start` in the SMAPI console to start a hunt on any day while standing in town, `trick_or_treat_stop` to end it, and `trick_or_treat_reset` to play again the same day.

## Co-op wedding guests

When a player marries in a co-op game, the other online players stand with the townsfolk beside the altar instead of in a row at the bottom of the screen, and show a heart and jump when the village celebrates after the vows. Players without the mod see the normal wedding.

![Online players stand beside the altar at a co-op wedding](https://raw.githubusercontent.com/cjber/stardew-qol/main/docs/screenshots/wedding-guests.png)

The other player stands with the townsfolk beside the altar.

## Obsolete mod scanner

Press F10 to open the scanner. It reads SMAPI's own compatibility list and your installed mods' manifests, then lists mods you no longer need: ones SMAPI marks obsolete, and old copies of mods that a newer installed mod replaced. When it finds something it opens on the title screen and lists each mod in the SMAPI console. Click Remove on a row, or Remove all, then restart the game.

![The obsolete mod scanner on the title screen](https://raw.githubusercontent.com/cjber/stardew-qol/main/docs/screenshots/obsolete-scanner.png)

The scanner on the title screen, listing obsolete and replaced mods with a Remove button on each row.

Removed mods are moved into `Mods/.obsolete-mod-scanner-removed/`, not deleted. Run `obsolete_restore` in the SMAPI console to list them and bring one back, and `obsolete_ignore` to stop flagging a mod.

## Settings

Settings live in `Mods/StardewQol/config.json` and also appear in Generic Mod Config Menu when installed. Each feature has an `Enabled` switch.

![The Homestead Helper settings page in Generic Mod Config Menu](https://raw.githubusercontent.com/cjber/stardew-qol/main/docs/screenshots/gmcm-settings.png)

The top of the settings page in Generic Mod Config Menu, showing the Reminders and Facing lock sections; the World Almanac section sits below the scroll.

- `Reminders`: `Enabled`, `OpenMenuKey` (default `F7`), `AlsoShowHudMessage` (default `false`) and `PlaySound` (default `true`).
- `FacingLock`: `Enabled`, `ToggleKey` (default `F8`), `ControllerToggleKey` (default `LeftStick`), `ShowIndicator` (default `true`) and `ShowHudMessages` (default `true`).
- `WorldAlmanac`: `Enabled`, `OpenKey` (default `F6`), `CopySeedKey` (default `F9`), `ShowSeedOnLoad` (default `true`) and `TeachAlmanacRecipe` (default `true`).
- `CandyHunt`: `Enabled`, `HuntSeconds` (default `180`, from 15 to 900) and `CandyGoal` (default `6`, from 1 to 20).
- `WeddingGuests`: `Enabled` and `Cheer` (default `true`).
- `ObsoleteScanner`: `Enabled`, `OpenMenuKey` (default `F10`), `LogFindingsOnLaunch` (default `true`), `OpenOnTitleWhenFound` (default `true`) and `IgnoredMods` (default empty).

Restart the game after changing an `Enabled` switch or editing the file by hand.

## Compatibility

Works in single player and multiplayer. In multiplayer each player keeps their own reminders and facing lock, and the host's farm details fill the World Almanac; install the mod on every player who wants to read it. New-game options are recorded when the host creates the farm with the mod installed. Uninstalling is safe and leaves saves loadable.

Saves that already hold reminders from the earlier reminders mod, or recorded new-game options from the earlier seed mod, are read and kept.

Homestead Helper replaces the separate Trick-or-Treat Candy Hunt, Co-op Wedding Guests and Obsolete Mod Scanner mods: remove them when you install it. Cursed Candy you already carry stays valid, and mods the old scanner moved can still be restored; their settings are not carried over. In co-op, every player who wants to join the candy hunt or be seated at a wedding needs the mod.

## Install

1. Install [SMAPI](https://smapi.io) 4.5.2 or later.
2. Unzip the download into your `Stardew Valley/Mods` folder.
3. Launch the game through SMAPI.

Source: https://github.com/cjber/stardew-qol
