<p align="center"><img src="media/icon-400.png" width="96" height="96" alt="Homestead Helper icon"></p>

<h1 align="center">Homestead Helper</h1>

<p align="center">Adds a farm briefing page, dated reminders, a lock for the farmer's facing direction, a World Almanac with your world seed and farm options, a Spirit's Eve candy hunt, seats for co-op players at weddings, and a scanner for obsolete mods to Stardew Valley.</p>

<p align="center">
<a href="https://github.com/cjber/stardew-qol/actions/workflows/ci.yml"><img src="https://github.com/cjber/stardew-qol/actions/workflows/ci.yml/badge.svg" alt="CI"></a>
<a href="https://github.com/cjber/stardew-qol/releases/latest"><img src="https://img.shields.io/github/v/release/cjber/stardew-qol" alt="Latest release"></a>
</p>

![The farmer hands a villager the treat they wished for on the town square at dusk, with the candy hunt panel above](docs/screenshots/candy-lead.png)

Trick-or-Treat Candy Hunt: find each villager the treat they wish for before the clock runs out.

## Install

1. Install [SMAPI](https://smapi.io) 4.5.2 or later for Stardew Valley 1.6.15.
2. Download the zip from the [releases page](https://github.com/cjber/stardew-qol/releases) and unzip it into your `Stardew Valley/Mods` folder, so you have `Mods/StardewQol/manifest.json`.
3. Launch the game through SMAPI. The console lists `Homestead Helper 1.1.1 by cjber`.

Generic Mod Config Menu is optional. When it is installed, all settings for the seven features appear together in its menu for this mod.

## Usage

Use F5 for the farm briefing, F7 for the reminders menu, F8 to lock and release your facing direction, F6 for the World Almanac page and F10 for the obsolete mod scanner, which also opens by itself on the title screen when it finds a mod to remove. The candy hunt starts by itself on the day before Spirit's Eve in Pelican Town, and wedding guests are seated by themselves at a co-op wedding. Each feature can be switched off in its own section of the mod's settings. The sections below give the full controls and console commands for each one.

## Farm briefing

Press F5 to open a one-page summary of the day ahead: today's and tomorrow's weather, birthdays and festivals in the next week, crops that are ripe, crops that will die unripe when the season ends, crops that need water, machines with a finished product, and your next reminders. Turn on `OpenEachMorning` to see it at the start of every day. The console command `briefing` opens it too.

![The farm briefing page on a late fall morning](docs/screenshots/farm-briefing.png)

The briefing on Fall 22: rain tomorrow, a birthday in two days, Spirit's Eve in five, ripe crops, pumpkins that will not finish before winter and three kegs ready to empty.

The briefing counts a crop as dying unripe when it will not finish growing before the last night of the season and does not grow in the next one. Crops in garden pots and the greenhouse are counted too.

## Reminders

Press F7 to open the reminders menu. Type a note, pick a season, day and year with the arrows, choose how often it repeats, and press Add. The list shows upcoming reminders by their next date, and the red X deletes one, which also cancels a pop-up still waiting that day.

Reminders show at the start of their day, once you can move.

![A reminder appears as a message box in Cindersap Forest](docs/screenshots/reminder-popup.png)

The reminder for Spring 4 appears as a message box in Cindersap Forest at 10:20 am.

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

![The farmer stands in a crop aisle with facing locked up](docs/screenshots/facing-lock.png)

The farmer stands in the aisle between two crop fields with facing locked up, so the watering can keeps aiming at the row above while the farmer walks along. The badge at the top left shows the held direction.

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

![The World Almanac page on a farm](docs/screenshots/world-almanac.png)

The World Almanac page, opened with F6.

Press F6 while you can move to open the World Almanac page. It lists the farm name and farm type, world seed, Community Center bundles, the year 1 completion guarantee, mine rewards, farm monsters, profit margin, starting cabins, cabin layout and legacy randomization.

The World Almanac recipe (5 Wood, 5 Fiber) is taught when a save loads. Hold the book and use it with the action button or right click to read the same page. Press F9 to copy the seed to the clipboard. The world seed also appears as a message when a save finishes loading, and `world_info` in the SMAPI console prints the same details.

The game forgets four choices once a farm exists: bundle type, the year 1 completion guarantee, starting cabins and cabin layout. Homestead Helper records them into a new save when you create a farm with it installed. On older saves these show as "Not recorded", except bundles, which the mod detects by comparing your bundles with the default set and labels "Remixed (detected)" if they differ. Custom farm types from other mods show their display name.

## Trick-or-Treat Candy Hunt

On Fall 26, the day before Spirit's Eve, walk into Pelican Town between 9:00 AM and 11:00 PM to start a candy hunt. Ten candies are hidden on tiles you can reach on foot: eight sweet treats and two Cursed Candy. The HUD shows the goal, your score, the countdown and up to three villager wishes.

![The candy hunt HUD in Pelican Town with three villager wishes](docs/screenshots/candy-hunt-hud.png)

Three candies found and one wish fulfilled. The hunt panel shows your score, time left and the other villagers’ requests.

![A villager asks for a candy](docs/screenshots/candy-villager-wish.png)

A villager with a wish asks for a candy by name. Hand it over for points and friendship.

![The Great Pumpkin finale with a direction hint](docs/screenshots/candy-finale.png)

The Great Pumpkin finale: the HUD gives a direction hint and a short countdown.

- Walk next to a sweet candy to pick it up for 10 points. It goes into your inventory, or drops at your feet if your inventory is full.
- Talk to a villager with a wish while carrying the candy they asked for. You get 50 points and 50 friendship points.
- Cursed Candy costs 20 points and slows you for 12 seconds. It does not count toward the goal.
- Find 6 sweet candies within 3 minutes to start the Great Pumpkin finale. You then have 45 seconds to find the hidden Golden Pumpkin, with a direction hint, for 80 more points. If the finale runs out, you keep your prize.
- Your score sets the prize. Trickster wins a Golden Pumpkin and 250g, Prankster 400g, and Spirit's Favourite adds Magic Rock Candy for 650g in total. Each second left on the countdown adds 1 point.

If the countdown ends before you reach the goal, you keep the candies you found. Leaving town during the candy stage ends the hunt; leaving during the finale still pays the prize.

The sweet candies are Cranberry Candy, Chocolate Cake, Cookies, Pink Cake, Pumpkin Pie, Maple Bar, Plum Pudding and Miner's Treat. Cursed Candy is a new item with its own sprite.

In co-op the host runs the hunt. Farmhands in town see the same HUD, pick up candies and hand in wishes, and every player still in town when the hunt is won gets the prize. The host confirms each wish hand-in before the candy leaves your inventory. With a shared wallet the gold is paid once for the team; with separate wallets each player gets it.

The console commands are run by the host:

- `trick_or_treat_start` starts a hunt now while you stand in Pelican Town, on any day.
- `trick_or_treat_stop` ends the hunt and removes its candies.
- `trick_or_treat_reset` clears today's record so you can play again today.

Spawned candies and the finale pumpkin are removed when the hunt ends, when the day ends and when a save loads.

## Co-op wedding guests

In a co-op game, when a player marries, every other online player stands with the townsfolk beside the altar instead of waiting in a row at the bottom of the screen. When the villagers celebrate after the vows, the guests show a heart and jump. In a wedding between two players, both are the couple and everyone else is a guest.

![Online players stand with the townsfolk beside the altar at a co-op wedding](docs/screenshots/wedding-guests.png)

A co-op wedding in Pelican Town: the other player stands with the townsfolk beside the altar instead of in a row at the bottom of the screen.

Up to seven guests stand beside the altar, filled in player order so every game puts each player on the same spot. Any more guests stand in the back row. Each player sees their own copy of the wedding, so a player without the mod sees the normal wedding. A single-player wedding has no guests, so nothing changes.

## Obsolete mod scanner

At launch the scanner reads SMAPI's own compatibility list and each installed mod's `manifest.json`, and flags mods you no longer need. When it finds something, the scanner window opens on the title screen and the SMAPI console lists each mod. Press F10 to open the window again, on the title screen or in a save.

![The obsolete mod scanner on the title screen](docs/screenshots/obsolete-scanner.png)

The scanner on the title screen, listing obsolete and replaced mods with a Remove button on each row.

| Tag | Meaning |
| --- | --- |
| Obsolete | SMAPI's compatibility list marks the mod obsolete, usually because the game or SMAPI now does what it did. |
| Replaced | SMAPI lists the mod's ID as a former ID of another mod that is also installed, so the old copy under its previous name can go. |

Click **Remove** on a row, or **Remove all**, then restart the game. Hover a row to read the full reason. SMAPI already reports duplicate copies, missing dependencies, missing DLLs and broken mods in its own log, so the scanner leaves those alone. Mods with an unreadable manifest are never flagged.

Removed mods are moved, not deleted, into `Mods/.obsolete-mod-scanner-removed/`, which SMAPI ignores because the name starts with a dot. Each removal records the mod's name, version and ID there. If a folder cannot be moved while the game runs, close the game and move it by hand.

The console commands are:

- `obsolete_scan` scans again and lists every flagged mod.
- `obsolete_remove <folder|unique ID|all>` moves flagged mods out of the Mods folder.
- `obsolete_restore [folder|unique ID|name|all]` lists removed mods, or moves matching ones back to the top of the Mods folder (a mod removed from a subfolder returns flattened, as `Parent_Child`).
- `obsolete_ignore <folder|unique ID>` stops flagging a mod; with no argument it lists ignored mods.
- `obsolete_unignore <folder|unique ID>` flags an ignored mod again.

## Settings

`Mods/StardewQol/config.json` is created on first launch. The settings also appear in Generic Mod Config Menu when installed.

![The Homestead Helper settings page in Generic Mod Config Menu](docs/screenshots/gmcm-settings.png)

The top of the settings page in Generic Mod Config Menu, showing the Reminders and Facing lock sections; the World Almanac section sits below the scroll.

The file has one section per feature:

```json
{
  "Briefing": {
    "Enabled": true,
    "OpenKey": "F5",
    "OpenEachMorning": false
  },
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
  },
  "CandyHunt": {
    "Enabled": true,
    "HuntSeconds": 180,
    "CandyGoal": 6
  },
  "WeddingGuests": {
    "Enabled": true,
    "Cheer": true
  },
  "ObsoleteScanner": {
    "Enabled": true,
    "OpenMenuKey": "F10",
    "LogFindingsOnLaunch": true,
    "OpenOnTitleWhenFound": true,
    "IgnoredMods": []
  }
}
```

- `Briefing.Enabled` switches the page, key and command off. `OpenKey` opens it, and `OpenEachMorning` opens it once you can move at the start of each day.
- `Reminders.Enabled` switches the reminders menu, pop-ups and commands off. `OpenMenuKey` is any SMAPI keybind, or blank for F7. `AlsoShowHudMessage` adds each reminder to the bottom-left message list. `PlaySound` plays a chime when a reminder pops up.
- `FacingLock.Enabled` switches the facing lock off. `ToggleKey` and `ControllerToggleKey` take any SMAPI key name, or `None` to disable one. `ShowIndicator` draws the top-left badge, and `ShowHudMessages` shows a HUD message when the lock changes.
- `WorldAlmanac.Enabled` switches the page, item, recipe, seed message and commands off. `OpenKey` opens the page, `CopySeedKey` copies the seed, `ShowSeedOnLoad` shows the seed message, and `TeachAlmanacRecipe` teaches the recipe on load.
- `CandyHunt.Enabled` switches the Spirit's Eve hunt and its commands off. `HuntSeconds` is the candy countdown, from 15 to 900 seconds, and `CandyGoal` is how many sweet candies start the finale, from 1 to 20. Values outside the range are clamped.
- `WeddingGuests.Enabled` switches guest seating off. `Cheer` turns the heart and jump after the vows on or off.
- `ObsoleteScanner.Enabled` switches the scanner window, launch log and commands off. `OpenMenuKey` opens the window, `LogFindingsOnLaunch` lists flagged mods in the SMAPI console at launch, and `OpenOnTitleWhenFound` opens the window once per launch on the title screen when something is flagged. `IgnoredMods` holds the unique IDs or Mods-relative folder paths to leave alone; change it with `obsolete_ignore` and `obsolete_unignore`, or edit the list by hand.

Each feature has its own default keys, so they do not clash: F5 for the briefing, F7 for reminders, F8 for the facing lock, F6 and F9 for the World Almanac, and F10 for the scanner. Restart the game after changing an `Enabled` switch or editing the file by hand.

## Languages

The mod is available in English, French, German, Hungarian, Italian, Japanese, Korean, Brazilian Portuguese, Russian, Simplified Chinese, Spanish and Turkish. All languages except English are machine translated. Corrections are welcome.

## Compatibility

Works in single player and multiplayer. In multiplayer each player keeps their own reminders and facing lock, and the host's farm details fill the World Almanac; install the mod on every player who wants to read it. New-game options are recorded when the host creates the farm with the mod installed. Uninstalling is safe and leaves saves loadable.

Saves that already hold reminders from the earlier reminders mod, or recorded new-game options from the earlier seed mod, are read and kept.

Homestead Helper replaces the separate Trick-or-Treat Candy Hunt, Co-op Wedding Guests and Obsolete Mod Scanner mods: remove them when you install it. Cursed Candy you already carry stays valid, and mods the old scanner moved stay in `Mods/.obsolete-mod-scanner-removed/`, where `obsolete_restore` still finds them. Their settings are not carried over.

The scanner runs on your own computer and scans your own Mods folder, so each player manages their own mods. The candy hunt and wedding guests need the mod on every player in co-op who wants to take part. The wedding guests edit the wedding scripts in `Data/Weddings` late, so another mod that replaces those scripts can override them.

## Development

Needs the .NET 6 SDK to build the mod and the .NET 8 SDK to run the tests. The mod build also needs a local Stardew Valley 1.6.15 install; the build package finds Steam or GOG installs, or set `GAME_PATH` to its folder.

```bash
scripts/gate.sh                  # tests, mod build, dist/stardew-qol.zip and SMAPI smoke
SKIP_MOD_BUILD=1 scripts/gate.sh # tests only, no game needed
scripts/smoke.sh                 # SMAPI smoke run on Xvfb in a new game
scripts/capture.sh               # rebuild every image in docs/screenshots on Xvfb, including a two-player LAN wedding
python3 scripts/build-icon.py    # redraw the almanac sprite and rebuild media/icon-400.png
```

The date, briefing, reminder, facing, almanac, candy hunt, wedding seating, mod scanning and interaction rules live in `Core/` and are covered by the xunit tests in `tests/`. Player-facing text lives in `StardewQol/i18n/default.json`; add `<locale>.json` next to it to translate. `tests/capture/StardewQol.Capture` is the test-only helper that stages the screenshots and runs the in-game checks under Xvfb; `StardewQol.CandyCapture` and `StardewQol.WeddingCapture` stage the candy hunt and wedding scenes.

## Contributing

See [CONTRIBUTING](https://github.com/cjber/.github/blob/main/CONTRIBUTING.md) and [SECURITY](https://github.com/cjber/.github/blob/main/SECURITY.md).

## Licence

[MIT](LICENSE). Third-party credits are in [THIRD_PARTY.md](THIRD_PARTY.md).

## Support

Free, with nothing locked behind it. If it saves you time, you can [sponsor me on GitHub](https://github.com/sponsors/cjber), which takes no fees, or [buy me a coffee on Ko-fi](https://ko-fi.com/cjber). For help or bug reports, [join me on Discord](https://discord.gg/FpHugGxRJY) or [open an issue](https://github.com/cjber/stardew-qol/issues).

[![Join me on Discord](https://raw.githubusercontent.com/cjber/forever-core/main/docs/discord-button.png)](https://discord.gg/FpHugGxRJY) [![Sponsor me on GitHub](https://raw.githubusercontent.com/cjber/forever-core/main/docs/github-sponsors-button.png)](https://github.com/sponsors/cjber) [![Support me on Ko-fi](https://raw.githubusercontent.com/cjber/forever-core/main/docs/kofi-button.png)](https://ko-fi.com/cjber)

Made by Cillian Berragan · [cillian.dev](https://cillian.dev/) · [GitHub](https://github.com/cjber)
