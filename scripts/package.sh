#!/usr/bin/env bash
# Package the built mod as dist/stardew-qol.zip.
set -euo pipefail
cd "$(dirname "$0")/.."

out=StardewQol/bin/Release/net6.0
stage=dist/stage/StardewQol
rm -rf dist/stage
mkdir -p "$stage/assets" "$stage/i18n"
cp "$out/StardewQol.dll" StardewQol/manifest.json "$stage/"
cp StardewQol/assets/* "$stage/assets/"
cp StardewQol/i18n/* "$stage/i18n/"
rm -f dist/stardew-qol.zip
(cd dist/stage && zip -qrD ../stardew-qol.zip StardewQol)
rm -rf dist/stage

python3 - <<'PY'
import json
import pathlib
import zipfile

path = "dist/stardew-qol.zip"
with zipfile.ZipFile(path) as z:
    names = sorted(z.namelist())
    # Everything under the mod's assets and i18n folders is loaded at runtime, so the zip must hold exactly those files.
    expected = sorted(
        ["StardewQol/StardewQol.dll", "StardewQol/manifest.json"]
        + [f"StardewQol/{folder}/{f.name}" for folder in ("assets", "i18n") for f in sorted(pathlib.Path("StardewQol", folder).iterdir())]
    )
    if names != expected:
        raise SystemExit(f"unexpected zip contents: {names}")
    manifest = json.loads(z.read("StardewQol/manifest.json"))
    if manifest["EntryDll"] != "StardewQol.dll" or manifest != json.load(open("StardewQol/manifest.json")):
        raise SystemExit("manifest in zip does not match the release")
print(f"Packaged {path} with {', '.join(names)}")
PY
