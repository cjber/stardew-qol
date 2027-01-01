# AGENTS.md

SMAPI mod for Stardew Valley 1.6.15 (SMAPI 4.5.2, C#, .NET 6) that bundles seven features: dated reminders, a farm briefing page, a facing-direction lock, a World Almanac page with the world seed and farm options, a Spirit's Eve candy hunt, co-op wedding guests, and an obsolete mod scanner.

## Commands

- Setup: install the .NET 6 SDK for the mod and the .NET 8 SDK for the tests. The mod build needs a local Stardew Valley install; the build package finds Steam or GOG installs, or set `GAME_PATH`.
- Tests only (no game install needed): `SKIP_MOD_BUILD=1 scripts/gate.sh`
- Gate (tests, mod build, `tests/StardewQol.GameTests` against the installed game's DLLs without launching it, `dist/stardew-qol.zip`, SMAPI smoke under Xvfb): `scripts/gate.sh`. `SKIP_SMOKE=1` skips the game launch.
- Screenshots: `scripts/capture.sh` regenerates every image in `docs/screenshots/` in one run on Xvfb: the test-only `tests/capture/StardewQol.Capture` mod (scanner, reminders, almanac, settings, facing lock; a new game created from the title screen), `StardewQol.CandyCapture` (the `candy-*` shots, lead image included) and `StardewQol.WeddingCapture` (a two-player LAN wedding for `wedding-guests`). `docs/store.json` lists the gallery order. `SQ_CAPTURE_SCREEN=1280x720x24 scripts/capture.sh scanner` photographs only the title screen scanner at that size, into `.cache/scanner-shots/`.
- Icon: `python3 scripts/build-icon.py` draws the World Almanac sprite into `StardewQol/assets/almanac.png` and builds `media/icon-400.png` from it.
- Release: bump `StardewQol/manifest.json` and `CHANGELOG.md`, run the gate, sign and push a `vX.Y.Z` tag on `main`, then upload `dist/stardew-qol.zip` to the GitHub release.

## Conventions

- `Core/` holds game-independent rules and is compiled into both the mod and the tests. Keep game and SMAPI types out of it.
- `StardewQol/ModEntry.cs` owns the shared config and GMCM registration; `ReminderFeature.cs`, `BriefingFeature.cs` (with `BriefingMenu.cs`), `FacingFeature.cs`, `AlmanacFeature.cs`, `CandyHuntFeature.cs`, `WeddingGuestsFeature.cs` and `ScannerFeature.cs` (with `ScannerMenu.cs`) own each feature's game glue. Only `StardewQol/manifest.json` carries the version, and it matches the release tag. `scripts/package.sh` ships every file under `StardewQol/assets` and `StardewQol/i18n`, so a new asset needs no list edit.
- Every player-facing string lives in `StardewQol/i18n/default.json` except the core almanac line keys, which are listed in `Core/Translations.cs`. Facing keys are listed in `Core/FacingText.cs`, briefing keys in `Core/BriefingText.cs`, candy hunt keys in `Core/CandyHuntText.cs`, wedding keys in `Core/WeddingGuestsText.cs` and scanner keys in `Core/ScannerText.cs`.
- The scanner reads SMAPI's `smapi-internal/metadata.json` and the Mods folder manifests with SMAPI's bundled Newtonsoft.Json (the mod references it from the game folder; the tests use the NuGet package). It only flags what SMAPI does not already report: obsolete and replaced mods. Removals move a folder into `Mods/.obsolete-mod-scanner-removed/` with a `removed.json` journal.
- Never use em or en dashes in any text or comment: use hyphens, commas or colons.
- No save files live in the repo: each capture and smoke run creates a fresh invented new game (or co-op host and farmhand) from the title screen, in `.cache/` on its own Xvfb, never the user's saves or display.

## Standards

- `repo-standards`
- `game-mod`
- `stardew-mod`

## Waivers

- MOD-15: the game DLLs cannot be fetched in CI; CI runs the unit tests only and `scripts/gate.sh` builds, packages and smokes locally.
