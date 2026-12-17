# AGENTS.md

SMAPI mod for Stardew Valley 1.6.15 (SMAPI 4.5.2, C#, .NET 6) that bundles six features: dated reminders, a facing-direction lock, a World Almanac page with the world seed and farm options, a Spirit's Eve candy hunt, co-op wedding guests, and an obsolete mod scanner.

## Commands

- Setup: install the .NET 6 SDK for the mod and the .NET 8 SDK for the tests. The mod build needs a local Stardew Valley install; the build package finds Steam or GOG installs, or set `GAME_PATH`.
- Tests only (no game install needed): `SKIP_MOD_BUILD=1 scripts/gate.sh`
- Gate (tests, mod build, `dist/stardew-qol.zip`, SMAPI smoke under Xvfb): `scripts/gate.sh`. `SKIP_SMOKE=1` skips the game launch.
- Screenshots: `scripts/capture.sh` runs the test-only `tests/capture/StardewQol.Capture` mod on Xvfb with the fixture save and rebuilds `docs/screenshots/`. `scripts/capture-candy.sh` (`StardewQol.CandyCapture`) rebuilds the `candy-*` shots, and `scripts/capture-wedding.sh` (`StardewQol.WeddingCapture`) runs a two-player LAN wedding for the `wedding-*` shots.
- Icon: `python3 scripts/build-icon.py` rebuilds `media/icon-400.png` from `StardewQol/assets/almanac.png`.
- Release: bump `StardewQol/manifest.json`, `StardewQol/StardewQol.csproj` and `CHANGELOG.md`, run the gate, sign and push a `vX.Y.Z` tag on `main`, then upload `dist/stardew-qol.zip` to the GitHub release.

## Conventions

- `Core/` holds game-independent rules and is compiled into both the mod and the tests. Keep game and SMAPI types out of it.
- `StardewQol/ModEntry.cs` owns the shared config and GMCM registration; `ReminderFeature.cs`, `FacingFeature.cs`, `AlmanacFeature.cs`, `CandyHuntFeature.cs`, `WeddingGuestsFeature.cs` and `ScannerFeature.cs` (with `ScannerMenu.cs`) own each feature's game glue. `StardewQol/manifest.json` `Version` matches the csproj `Version` and the release tag.
- Every player-facing string lives in `StardewQol/i18n/default.json` except the core almanac line keys, which are listed in `Core/Translations.cs`. Facing keys are listed in `Core/FacingText.cs`, candy hunt keys in `Core/CandyHuntText.cs`, wedding keys in `Core/WeddingGuestsText.cs` and scanner keys in `Core/ScannerText.cs`.
- The scanner reads SMAPI's `smapi-internal/metadata.json` and the Mods folder manifests with SMAPI's bundled Newtonsoft.Json (the mod references it from the game folder; the tests use the NuGet package). It only flags what SMAPI does not already report: obsolete and replaced mods. Removals move a folder into `Mods/.obsolete-mod-scanner-removed/` with a `removed.json` journal.
- Never use em or en dashes in any text or comment: use hyphens, commas or colons.
- The fixture saves in `tests/fixtures/save/` are repo-local; game runs use `.cache/` and Xvfb, never the user's saves or display.

## Standards

- `repo-standards`
- `game-mod`
- `stardew-mod`

## Waivers

- MOD-15: the game DLLs cannot be fetched in CI; CI runs the unit tests only and `scripts/gate.sh` builds, packages and smokes locally.
