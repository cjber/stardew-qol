# AGENTS.md

SMAPI mod for Stardew Valley 1.6.15 (SMAPI 4.5.2, C#, .NET 6) that bundles three farm-hand tools: dated reminders, a facing-direction lock, and a World Almanac page with the world seed and farm options.

## Commands

- Setup: install the .NET 6 SDK for the mod and the .NET 8 SDK for the tests. The mod build needs a local Stardew Valley install; the build package finds Steam or GOG installs, or set `GAME_PATH`.
- Tests only (no game install needed): `SKIP_MOD_BUILD=1 scripts/gate.sh`
- Gate (tests, mod build, `dist/stardew-qol.zip`, SMAPI smoke under Xvfb): `scripts/gate.sh`. `SKIP_SMOKE=1` skips the game launch.
- Screenshots: `scripts/capture.sh` runs the test-only `tests/capture/StardewQol.Capture` mod on Xvfb with the fixture save and rebuilds `docs/screenshots/`.
- Icon: `python3 scripts/build-icon.py` rebuilds `media/icon-400.png` from `StardewQol/assets/almanac.png`.
- Release: bump `StardewQol/manifest.json`, `StardewQol/StardewQol.csproj` and `CHANGELOG.md`, run the gate, sign and push a `vX.Y.Z` tag on `main`, then upload `dist/stardew-qol.zip` to the GitHub release.

## Conventions

- `Core/` holds game-independent rules and is compiled into both the mod and the tests. Keep game and SMAPI types out of it.
- `StardewQol/ModEntry.cs` owns the shared config and GMCM registration; `ReminderFeature.cs`, `FacingFeature.cs` and `AlmanacFeature.cs` own each feature's game glue. `StardewQol/manifest.json` `Version` matches the csproj `Version` and the release tag.
- Every player-facing string lives in `StardewQol/i18n/default.json` except the core almanac line keys, which are listed in `Core/Translations.cs`. Facing keys are listed in `Core/FacingText.cs`.
- Never use em or en dashes in any text or comment: use hyphens, commas or colons.
- The fixture saves in `tests/fixtures/save/` are repo-local; game runs use `.cache/` and Xvfb, never the user's saves or display.

## Standards

- `repo-standards`
- `game-mod`
- `stardew-mod`

## Waivers

- MOD-15: the game DLLs cannot be fetched in CI; CI runs the unit tests only and `scripts/gate.sh` builds, packages and smokes locally.
