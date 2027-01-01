# Changelog

All notable changes to this project are documented here. The format follows
[Keep a Changelog](https://keepachangelog.com/en/1.1.0/) and the project uses
[Semantic Versioning](https://semver.org/).

## [Unreleased]

### Fixed

- Typing a reminder no longer closes the menu or triggers game shortcuts when the mouse is away from the text box.
- Deleting a later reminder no longer cancels one that is waiting to pop up today.
- `lockfacing up`, `right`, `down` and `left` now turn the farmer to that direction as well as locking it.
- In split screen, each player has their own facing lock.
- A candy hunt started before villagers reach town now gains its wishes as they arrive.
- The obsolete mod scanner no longer sits under the title screen's Back sign.

## [1.2.0] - 2026-12-30

### Added

- Machine translations for French, German, Hungarian, Italian, Japanese, Korean, Brazilian Portuguese, Russian, Simplified Chinese, Spanish and Turkish.

### Fixed

- The World Almanac page's close button stays fully visible at 1280 pixels wide and after resizing the window.
- The farm briefing no longer counts wild spring onions and ginger as crops, so a new farm shows none ready to harvest.
- The facing lock badge moves below the toolbar when the toolbar is at the top of the screen and would cover the held direction.
- The facing lock badge no longer covers the floor number in the mines and the volcano.
- The facing lock badge moves beside the movement tutorial while the tutorial is on screen.

## [1.1.1] - 2026-12-23

### Fixed

- Adding a reminder for today now says it pops up when the menu closes.
- The candy hunt now runs on Fall 26, the day before Spirit's Eve, because the town is closed on the festival day.
- The candy hunt waits for cutscenes and screen transitions to finish before it starts.
- The candy hunt's goal, hand-in instructions and results appear in a wrapped corner box, so none of the text starts off screen.
- When the host leaves town and ends the candy hunt, farmhands are told that the host left instead of that they did.

## [1.1.0] - 2026-12-18

### Changed

- The release package ships every file under `assets` and `i18n`, and the release check compares only `manifest.json` with the tag.
- The facing lock badge is drawn as a vanilla box with an arrow for the held direction and the lock message no longer shows an empty icon box.
- The World Almanac icon is redrawn as a green book with a gold sun.

### Added

- Farm briefing: press F5 (or run `briefing`) for one page with today's and tomorrow's weather, birthdays and festivals in the next week, ripe crops, crops that will die unripe at season end, crops that need water, finished machines and your next reminders. It can open itself each morning.
- `Briefing` settings (`Enabled`, `OpenKey`, `OpenEachMorning`), also in Generic Mod Config Menu.
- Trick-or-Treat Candy Hunt: on Spirit's Eve, find candies hidden around Pelican Town before the countdown ends, hand villagers the candy they wish for, avoid Cursed Candy and find the Great Pumpkin for a bigger prize. Works in co-op.
- Co-op wedding guests: at a co-op wedding, the other online players stand beside the altar with the townsfolk and cheer after the vows.
- `CandyHunt` settings (`Enabled`, `HuntSeconds`, `CandyGoal`) and `WeddingGuests` settings (`Enabled`, `Cheer`), also in Generic Mod Config Menu.
- Obsolete mod scanner: finds installed mods that SMAPI marks obsolete or that a newer installed mod replaced, opens a window on the title screen (or F10 in a save) to move them out of the Mods folder, and keeps every removal reversible with a restore command and an ignore list. SMAPI already reports duplicates, missing dependencies and broken mods, so those are not repeated.
- `ObsoleteScanner` settings (`Enabled`, `OpenMenuKey`, `LogFindingsOnLaunch`, `OpenOnTitleWhenFound`, `IgnoredMods`), also in Generic Mod Config Menu.
- The `obsolete_scan`, `obsolete_remove`, `obsolete_restore`, `obsolete_ignore` and `obsolete_unignore` console commands.
- The `trick_or_treat_start`, `trick_or_treat_stop` and `trick_or_treat_reset` console commands.

## [1.0.0] - 2026-12-17

### Added

- Dated reminders with a menu on F7, repeat choices from once to once a year, console commands and per-player save data.
- A facing-direction lock on F8 with an optional top-left badge, HUD messages, event release and `lockfacing` commands.
- A World Almanac page on F6, a craftable World Almanac item and recipe, the seed message on load, seed copying on F9 and the `world_info` command.
- One `config.json` with a section and an `Enabled` switch for each feature, and Generic Mod Config Menu support.
- Translation files for the mod's player-facing text, with English included.
- A scripted SMAPI smoke run, a capture pipeline for the README and store screenshots, and a pixel-art icon from the World Almanac sprite.
- Reading reminders and recorded new-game options saved by the earlier separate mods.
