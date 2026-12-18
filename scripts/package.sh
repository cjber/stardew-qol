#!/usr/bin/env bash
# Package the built mod as dist/stardew-qol.zip.
set -euo pipefail
cd "$(dirname "$0")/.."

out=StardewQol/bin/Release/net6.0
stage=dist/stage/StardewQol
rm -rf dist/stage
mkdir -p "$stage/assets" "$stage/i18n"
cp "$out/StardewQol.dll" StardewQol/manifest.json "$stage/"
# Ship every tracked file under assets and i18n: the mod loads them at runtime.
git ls-files -z StardewQol/assets StardewQol/i18n | while IFS= read -r -d '' f; do cp "$f" "$stage/${f#StardewQol/}"; done
rm -f dist/stardew-qol.zip
(cd dist/stage && zip -qrD ../stardew-qol.zip StardewQol)
rm -rf dist/stage

python3 - <<'PY'
import json
import subprocess
import zipfile

path = "dist/stardew-qol.zip"
with zipfile.ZipFile(path) as z:
    names = sorted(z.namelist())
    # Everything tracked under the mod's assets and i18n folders is loaded at runtime, so the zip must hold exactly those files.
    tracked = subprocess.check_output(["git", "ls-files", "StardewQol/assets", "StardewQol/i18n"], text=True).split()
    expected = sorted(["StardewQol/StardewQol.dll", "StardewQol/manifest.json"] + tracked)
    if names != expected:
        raise SystemExit(f"unexpected zip contents: {names}")
    manifest = json.loads(z.read("StardewQol/manifest.json"))
    if manifest["EntryDll"] != "StardewQol.dll":
        raise SystemExit("manifest in zip does not name StardewQol.dll")
print(f"Packaged {path} with {', '.join(names)}")
PY
