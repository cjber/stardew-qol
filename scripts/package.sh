#!/usr/bin/env bash
# Package the built mod as dist/stardew-qol.zip.
set -euo pipefail
cd "$(dirname "$0")/.."

out=StardewQol/bin/Release/net6.0
stage=dist/stage/StardewQol
rm -rf dist/stage
mkdir -p "$stage/assets" "$stage/i18n"
cp "$out/StardewQol.dll" StardewQol/manifest.json "$stage/"
cp StardewQol/assets/almanac.png StardewQol/assets/cursed-candy.png "$stage/assets/"
cp StardewQol/i18n/default.json "$stage/i18n/"
rm -f dist/stardew-qol.zip
(cd dist/stage && zip -qrD ../stardew-qol.zip StardewQol)
rm -rf dist/stage

python3 - <<'PY'
import json
import re
import zipfile

path = "dist/stardew-qol.zip"
with zipfile.ZipFile(path) as z:
    names = sorted(z.namelist())
    expected = sorted([
        "StardewQol/StardewQol.dll",
        "StardewQol/manifest.json",
        "StardewQol/assets/almanac.png",
        "StardewQol/assets/cursed-candy.png",
        "StardewQol/i18n/default.json",
    ])
    if names != expected:
        raise SystemExit(f"unexpected zip contents: {names}")
    manifest = json.loads(z.read("StardewQol/manifest.json"))
    version = re.search(r"<Version>([^<]+)</Version>", open("StardewQol/StardewQol.csproj").read()).group(1)
    if manifest["Version"] != version or manifest["EntryDll"] != "StardewQol.dll":
        raise SystemExit("manifest in zip does not match the release")
print(f"Packaged {path} with {', '.join(names)}")
PY
