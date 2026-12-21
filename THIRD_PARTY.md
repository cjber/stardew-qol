# Third-party notices

Homestead Helper ships no borrowed code or data. The World Almanac sprite, the Cursed Candy sprite, the icon, screenshots and text were made for this project. The icon is built from the mod's own World Almanac sprite. The candy hunt's sweet candies and prizes are existing Stardew Valley items drawn with the game's own sprites at runtime; no game files are redistributed. Screenshots are captures of the game running the mod.

The World Almanac came from peon.gg request 354 (https://peon.gg/requests/354). The obsolete mod scanner was folded in from the author's own Obsolete Mod Scanner mod (https://github.com/cjber/obsolete-mod-scanner), MIT; at run time it reads SMAPI's `smapi-internal/metadata.json` from the player's own install and ships no copy of it.

It builds against and runs on:

- [SMAPI](https://github.com/Pathoschild/SMAPI) 4.5.2, LGPL-3.0.
- Harmony (0Harmony) by Andreas Pardeike, bundled with SMAPI, MIT licence: https://github.com/pardeike/Harmony
- Newtonsoft.Json, bundled with SMAPI (MIT), referenced from the game folder: https://github.com/JamesNK/Newtonsoft.Json
- [Pathoschild.Stardew.ModBuildConfig](https://github.com/Pathoschild/SMAPI-ModBuildConfig) 4.4.0, MIT.

The tests use `tests/StardewQol.Tests/fixtures/smapi-metadata.json`, a copy of SMAPI 4.5.2's `smapi-internal/metadata.json` (LGPL-3.0, licence beside it as `fixtures/SMAPI-LICENSE.txt`). It is used only by the tests and is not shipped in the mod package. The tests use Newtonsoft.Json 13.0.4 (MIT), xunit 2.9.3 and xunit.runner.visualstudio 4.0.2 (Apache-2.0), and Microsoft.NET.Test.Sdk 18.13.0 (MIT).

## Player requests

Built from the following peon.gg player requests:

- [Allow co-op friends as wedding guests](https://peon.gg/requests/165) (peon.gg #165)
- [Detect obsolete mods and suggest removal](https://peon.gg/requests/168) (peon.gg #168)
- [Add scheduled reminder pop-ups](https://peon.gg/requests/355) (peon.gg #355)
- [Lock facing direction while walking](https://peon.gg/requests/356) (peon.gg #356)
- [Add a trick-or-treat candy hunt event](https://peon.gg/requests/362) (peon.gg #362)
