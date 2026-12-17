# Homestead Helper

Adds dated reminders, a lock for the farmer's facing direction, and a World Almanac with your world seed and farm options to Stardew Valley.

For Stardew Valley 1.6.15 with SMAPI 4.5.2 or later.

![The World Almanac page on a farm](https://raw.githubusercontent.com/cjber/stardew-qol/main/docs/screenshots/world-almanac.png)

The World Almanac shows the farm name, world seed, Community Center bundles, year 1 guarantee, mine rewards, farm monsters, profit margin, starting cabins, cabin layout and legacy randomization on one page.

## Reminders

Press F7 to open the reminders menu. Type a note, pick a season, day and year, choose how often it repeats, and press Add. Reminders show once on the date or repeat every set number of days, every week, every season or every year. They pop up as a message box at the start of the day once you can move, show at most once per day, and are saved with your farm. In multiplayer each player keeps their own.

![A reminder appears as a message box in Cindersap Forest](https://raw.githubusercontent.com/cjber/stardew-qol/main/docs/screenshots/reminder-popup.png)

A reminder appears in Cindersap Forest at 10:20 am.

![The reminders menu lists four upcoming reminders](https://raw.githubusercontent.com/cjber/stardew-qol/main/docs/screenshots/reminders-menu.png)

The reminders menu lists upcoming reminders by their next date, and the red X deletes one.

The console commands are `reminder_add`, `reminder_list`, `reminder_remove` and `reminder_menu`. For example, `reminder_add fall 16 every 112 Stardew Valley Fair: bring 9 items`.

## Facing lock

Press F8 to lock your current facing direction and press it again to release it. On a controller, click the left stick. Walking, tools and interaction keep the locked facing while the badge at the top left shows the held direction. The lock releases during events and resets each morning, and applies to your own player only in multiplayer.

![The farmer walks right along a row of machines while facing stays locked up](https://raw.githubusercontent.com/cjber/stardew-qol/main/docs/screenshots/facing-lock.png)

The farmer walks along a row of machines with facing locked up.

The console command is `lockfacing` with `on`, `off`, `toggle`, `status`, `up`, `right`, `down` or `left`.

## World Almanac

Press F6 to open the World Almanac page. The World Almanac recipe (5 Wood, 5 Fiber) is taught when a save loads; hold the book and use it to read the page. Press F9 to copy the seed to the clipboard. The seed also appears as a message when a save loads. The console command `world_info` prints the same details.

The game forgets the bundle type, the year 1 guarantee, starting cabins and cabin layout after a farm is created. Homestead Helper records them when you create a new farm with the mod installed. On older saves they show as "Not recorded", except bundles, which are detected from your save.

## Settings

Settings live in `Mods/StardewQol/config.json` and also appear in Generic Mod Config Menu when installed. Each feature has an `Enabled` switch.

![The Homestead Helper settings page in Generic Mod Config Menu](https://raw.githubusercontent.com/cjber/stardew-qol/main/docs/screenshots/gmcm-settings.png)

The top of the settings page in Generic Mod Config Menu, showing the Reminders and Facing lock sections; the World Almanac section sits below the scroll.

- `Reminders`: `Enabled`, `OpenMenuKey` (default `F7`), `AlsoShowHudMessage` (default `false`) and `PlaySound` (default `true`).
- `FacingLock`: `Enabled`, `ToggleKey` (default `F8`), `ControllerToggleKey` (default `LeftStick`), `ShowIndicator` (default `true`) and `ShowHudMessages` (default `true`).
- `WorldAlmanac`: `Enabled`, `OpenKey` (default `F6`), `CopySeedKey` (default `F9`), `ShowSeedOnLoad` (default `true`) and `TeachAlmanacRecipe` (default `true`).

Restart the game after changing an `Enabled` switch or editing the file by hand.

## Compatibility

Works in single player and multiplayer. In multiplayer each player keeps their own reminders and facing lock, and the host's farm details fill the World Almanac; install the mod on every player who wants to read it. New-game options are recorded when the host creates the farm with the mod installed. Uninstalling is safe and leaves saves loadable.

Saves that already hold reminders from the earlier reminders mod, or recorded new-game options from the earlier seed mod, are read and kept.

## Install

1. Install [SMAPI](https://smapi.io) 4.5.2 or later.
2. Unzip the download into your `Stardew Valley/Mods` folder.
3. Launch the game through SMAPI.

Source: https://github.com/cjber/stardew-qol
