<p align="center"><img src="media/icon-400.png" width="96" height="96" alt="Homestead Helper icon"></p>

<h1 align="center">Homestead Helper</h1>

<p align="center">Adds dated reminders, a lock for the farmer's facing direction, and a World Almanac with your world seed and farm options to Stardew Valley.</p>

<p align="center">
<a href="https://github.com/cjber/stardew-qol/actions/workflows/ci.yml"><img src="https://github.com/cjber/stardew-qol/actions/workflows/ci.yml/badge.svg" alt="CI"></a>
<a href="https://github.com/cjber/stardew-qol/releases/latest"><img src="https://img.shields.io/github/v/release/cjber/stardew-qol" alt="Latest release"></a>
</p>

![The World Almanac page on a farm](docs/screenshots/world-almanac.png)

The World Almanac page in a farm with seed 424242, remixed bundles, remixed mine rewards, the year 1 completion guarantee, a 75% profit margin and one separate cabin. Press F6, read the craftable World Almanac, or check the message when a save loads.

## Install

1. Install [SMAPI](https://smapi.io) 4.5.2 or later for Stardew Valley 1.6.15.
2. Download the zip from the [releases page](https://github.com/cjber/stardew-qol/releases) and unzip it into your `Stardew Valley/Mods` folder, so you have `Mods/StardewQol/manifest.json`.
3. Launch the game through SMAPI. The console lists `Homestead Helper 1.0.0 by cjber`.

Generic Mod Config Menu is optional. When it is installed, all settings for the three features appear together in its menu for this mod.

## Usage

Use F7 for the reminders menu, F8 to lock and release your facing direction, and F6 for the World Almanac page. Each feature can be switched off in its own section of the mod's settings. The sections below give the full controls and console commands for each one.

## Reminders

Press F7 to open the reminders menu. Type a note, pick a season, day and year with the arrows, choose how often it repeats, and press Add. The list shows upcoming reminders by their next date, and the red X deletes one, which also cancels a pop-up still waiting that day.

![A reminder appears as a message box in Cindersap Forest](docs/screenshots/reminder-popup.png)

The reminder for Spring 4 appears as a message box in Cindersap Forest at 10:20 am. Reminders show at the start of their day, once you can move.

![The reminders menu lists four upcoming reminders](docs/screenshots/reminders-menu.png)

The reminders menu with four upcoming reminders: Spring 5 every 7 days, Spring 7 every 28 days, Fall 13 once and Fall 16 every 112 days.

A reminder can show once, every 1 to 7 days, every 10, 14 or 21 days, every season, every 56 days or every year. It shows at most once per day, including after loading or joining a save mid-day. One-off reminders are removed after they show. A pop-up left queued when the day ends does not carry over to the next day. Reminders are saved with your farm, and in multiplayer each player has their own.

The console commands work once a save is loaded:

- `reminder_add <season> <day> [y<year>] [every <days>] <text>` adds a reminder. Without a year it uses the next time that date comes round.
- `reminder_add in <days> [every <days>] <text>` adds a reminder a number of days from today.
- `reminder_list` lists reminders by the date they next show, with their IDs.
- `reminder_remove <id>` deletes a reminder.
- `reminder_menu` opens the menu.

For example, `reminder_add fall 16 every 112 Stardew Valley Fair: bring 9 items` and `reminder_add in 3 Check the cask`.

## Facing lock

Press F8 while you play to lock your current facing direction, and press it again to release the lock. On a controller, click the left stick. Each press shows a HUD message, and while the lock is held a badge at the top left shows the held direction.

![The farmer walks right along a row of machines while facing stays locked up](docs/screenshots/facing-lock.png)

The farmer walks along a row of kegs and preserves jars with facing locked up. The badge at the top left shows the held direction, and the HUD message confirms the lock.

While the lock is held, walking in any direction keeps the same facing, walk animation and facing tile for tools, interaction, machine placement and trellis crops. Tools still work and objects can still be placed; tool use aimed by facing targets the locked tile. Object placement with a mouse cursor still follows the cursor; controller and other non-mouse placement uses the tile in front of the locked direction. The lock releases during events and resets at the start of a new day, and it is not saved. It applies to the local player only in multiplayer.

The console command is `lockfacing`:

```text
lockfacing            toggle the lock
lockfacing on         lock the current facing
lockfacing off        release the lock
lockfacing status     print the lock state and current facing
lockfacing up         lock facing up
lockfacing right      lock facing right
lockfacing down       lock facing down
lockfacing left       lock facing left
```

## World Almanac

Press F6 while you can move to open the World Almanac page. It lists the farm name and farm type, world seed, Community Center bundles, the year 1 completion guarantee, mine rewards, farm monsters, profit margin, starting cabins, cabin layout and legacy randomization.

The World Almanac recipe (5 Wood, 5 Fiber) is taught when a save loads. Hold the book and use it with the action button or right click to read the same page. Press F9 to copy the seed to the clipboard. The world seed also appears as a message when a save finishes loading, and `world_info` in the SMAPI console prints the same details.

The game forgets four choices once a farm exists: bundle type, the year 1 completion guarantee, starting cabins and cabin layout. Homestead Helper records them into a new save when you create a farm with it installed. On older saves these show as "Not recorded", except bundles, which the mod detects by comparing your bundles with the default set and labels "Remixed (detected)" if they differ. Custom farm types from other mods show their display name.

## Settings

`Mods/StardewQol/config.json` is created on first launch. The settings also appear in Generic Mod Config Menu when installed.

![The Homestead Helper settings page in Generic Mod Config Menu](docs/screenshots/gmcm-settings.png)

The top of the settings page in Generic Mod Config Menu, showing the Reminders and Facing lock sections; the World Almanac section sits below the scroll.

The file has one section per feature:

```json
{
  "Reminders": {
    "Enabled": true,
    "OpenMenuKey": "F7",
    "AlsoShowHudMessage": false,
    "PlaySound": true
  },
  "FacingLock": {
    "Enabled": true,
    "ToggleKey": "F8",
    "ControllerToggleKey": "LeftStick",
    "ShowIndicator": true,
    "ShowHudMessages": true
  },
  "WorldAlmanac": {
    "Enabled": true,
    "OpenKey": "F6",
    "CopySeedKey": "F9",
    "ShowSeedOnLoad": true,
    "TeachAlmanacRecipe": true
  }
}
```

- `Reminders.Enabled` switches the reminders menu, pop-ups and commands off. `OpenMenuKey` is any SMAPI keybind, or blank for F7. `AlsoShowHudMessage` adds each reminder to the bottom-left message list. `PlaySound` plays a chime when a reminder pops up.
- `FacingLock.Enabled` switches the facing lock off. `ToggleKey` and `ControllerToggleKey` take any SMAPI key name, or `None` to disable one. `ShowIndicator` draws the top-left badge, and `ShowHudMessages` shows a HUD message when the lock changes.
- `WorldAlmanac.Enabled` switches the page, item, recipe, seed message and commands off. `OpenKey` opens the page, `CopySeedKey` copies the seed, `ShowSeedOnLoad` shows the seed message, and `TeachAlmanacRecipe` teaches the recipe on load.

Each feature has its own default keys, so the three do not clash: F7 for reminders, F8 for the facing lock, and F6 and F9 for the World Almanac. Restart the game after changing an `Enabled` switch or editing the file by hand.

## Compatibility

Works in single player and multiplayer. In multiplayer each player keeps their own reminders and facing lock, and the host's farm details fill the World Almanac; install the mod on every player who wants to read it. New-game options are recorded when the host creates the farm with the mod installed. Uninstalling is safe and leaves saves loadable.

Saves that already hold reminders from the earlier reminders mod, or recorded new-game options from the earlier seed mod, are read and kept.

## Development

Needs the .NET 6 SDK to build the mod and the .NET 8 SDK to run the tests. The mod build also needs a local Stardew Valley 1.6.15 install; the build package finds Steam or GOG installs, or set `GAME_PATH` to its folder.

```bash
scripts/gate.sh                  # tests, mod build, dist/stardew-qol.zip and SMAPI smoke
SKIP_MOD_BUILD=1 scripts/gate.sh # tests only, no game needed
scripts/smoke.sh                 # SMAPI smoke run on Xvfb with the fixture save
scripts/capture.sh               # rebuild docs/screenshots on Xvfb
python3 scripts/build-icon.py    # rebuild media/icon-400.png from the almanac sprite
```

The date, reminder, facing, almanac and interaction rules live in `Core/` and are covered by the xunit tests in `tests/`. Player-facing text lives in `StardewQol/i18n/default.json`; add `<locale>.json` next to it to translate. `tests/capture/StardewQol.Capture` is the test-only helper that stages the screenshots and runs the in-game checks under Xvfb.

## Contributing

See [CONTRIBUTING](https://github.com/cjber/.github/blob/main/CONTRIBUTING.md) and [SECURITY](https://github.com/cjber/.github/blob/main/SECURITY.md).

## Licence

[MIT](LICENSE). Third-party credits are in [THIRD_PARTY.md](THIRD_PARTY.md).
