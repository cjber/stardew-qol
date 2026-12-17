#!/usr/bin/env bash
# Rebuild docs/screenshots/wedding-guests.png and wedding-cheer.png from a real two-player LAN wedding on Xvfb.
set -euo pipefail
cd "$(dirname "$0")/.."

GAME_PATH="${GAME_PATH:-$HOME/.local/share/Steam/steamapps/common/Stardew Valley}"
if [ -x "$HOME/.dotnet/dotnet" ] && ! command -v dotnet >/dev/null 2>&1; then
  export PATH="$HOME/.dotnet:$PATH"
fi
export DOTNET_CLI_HOME="${DOTNET_CLI_HOME:-$HOME}"
DOTNET="$(command -v dotnet)"
SCREEN="${SQ_WEDDING_SCREEN:-1600x900x24}"
SAVE_SLOT="CaptureFarm_424243"

if [ ! -x "$GAME_PATH/StardewModdingAPI" ]; then
  echo "Stardew Valley with SMAPI not found at '$GAME_PATH' (set GAME_PATH)." >&2
  exit 1
fi

CACHE="$PWD/.cache/wedding"
MODS="$CACHE/mods"
DATA="$CACHE/sdv-data"
SHOTS="$CACHE/shots"
HOST_LOG="$CACHE/host.log"
FARM_LOG="$CACHE/farm.log"
FIFO="$CACHE/stdin"

"$DOTNET" build StardewQol -c Release --nologo -v q -p:GamePath="$GAME_PATH"
"$DOTNET" build tests/capture/StardewQol.WeddingCapture -c Release --nologo -v q -p:GamePath="$GAME_PATH"

rm -rf "$CACHE"
mkdir -p "$MODS/StardewQol" "$MODS/StardewQolWeddingCapture" "$DATA/host/StardewValley/Saves" "$DATA/farm/StardewValley" "$SHOTS"
cp StardewQol/bin/Release/net6.0/StardewQol.dll StardewQol/manifest.json "$MODS/StardewQol/"
cp -a StardewQol/i18n StardewQol/assets "$MODS/StardewQol/"
cp tests/capture/StardewQol.WeddingCapture/bin/Release/net6.0/StardewQolWeddingCapture.dll \
  tests/capture/StardewQol.WeddingCapture/manifest.json "$MODS/StardewQolWeddingCapture/"
cp -a "tests/fixtures/save/$SAVE_SLOT" "$DATA/host/StardewValley/Saves/"

mkfifo "$FIFO"
host_pid=""
farm_pid=""
cleanup() {
  for pid in "$host_pid" "$farm_pid"; do
    if [ -n "$pid" ]; then kill -TERM -- "-$pid" 2>/dev/null || true; fi
  done
  sleep 1
  for pid in "$host_pid" "$farm_pid"; do
    if [ -n "$pid" ]; then kill -KILL -- "-$pid" 2>/dev/null || true; fi
  done
  exec 3>&- 2>/dev/null || true
  rm -f "$FIFO"
}
trap cleanup EXIT INT TERM

# Each game instance gets its own Xvfb so the two windows never overlap.
setsid xvfb-run -a -s "-screen 0 $SCREEN" env \
  SDL_AUDIODRIVER=dummy ALSOFT_DRIVERS=null XDG_CONFIG_HOME="$DATA/host" \
  SQ_WEDDING_ROLE=host SQ_WEDDING_SAVE="$SAVE_SLOT" SQ_WEDDING_OUT="$SHOTS" \
  "$GAME_PATH/StardewModdingAPI" --mods-path "$MODS" < "$FIFO" > "$HOST_LOG" 2>&1 &
host_pid=$!
exec 3>"$FIFO"

for _ in $(seq 1 60); do
  if grep -q "hosting $SAVE_SLOT" "$HOST_LOG" 2>/dev/null; then break; fi
  if ! kill -0 "$host_pid" 2>/dev/null; then break; fi
  sleep 1
done
if ! grep -q "hosting $SAVE_SLOT" "$HOST_LOG" 2>/dev/null; then
  echo "capture-wedding: host did not load the save" >&2
  tail -40 "$HOST_LOG" >&2
  exit 1
fi
sleep 3

setsid xvfb-run -a -s "-screen 0 $SCREEN" env \
  SDL_AUDIODRIVER=dummy ALSOFT_DRIVERS=null XDG_CONFIG_HOME="$DATA/farm" \
  SQ_WEDDING_ROLE=farm SQ_WEDDING_FARMHAND=Juniper SQ_WEDDING_OUT="$SHOTS" \
  "$GAME_PATH/StardewModdingAPI" --mods-path "$MODS" < "$FIFO" > "$FARM_LOG" 2>&1 &
farm_pid=$!

for _ in $(seq 1 180); do
  if grep -q "capture complete" "$HOST_LOG" 2>/dev/null; then break; fi
  if grep -q "wedding ended before all captures" "$HOST_LOG" 2>/dev/null; then break; fi
  if ! kill -0 "$host_pid" 2>/dev/null; then break; fi
  sleep 1
done

if grep -E '\[Homestead Helper\] (ERROR|WARN)|\[Homestead Helper Wedding Capture\].*(failed|Exception|ERROR)' "$HOST_LOG" "$FARM_LOG"; then
  echo "capture-wedding: SMAPI reported an error" >&2
  exit 1
fi
if ! grep -q "capture complete" "$HOST_LOG"; then
  echo "capture-wedding: game did not finish the capture sequence" >&2
  tail -60 "$HOST_LOG" >&2
  echo "farm log:" >&2
  tail -20 "$FARM_LOG" >&2
  exit 1
fi
for shot in wedding-guests wedding-cheer; do
  if [ ! -f "$SHOTS/$shot.png" ]; then
    echo "capture-wedding: missing $shot.png" >&2
    exit 1
  fi
done

mkdir -p docs/screenshots
for shot in wedding-guests wedding-cheer; do
  cp "$SHOTS/$shot.png" "docs/screenshots/$shot.png"
done
echo "Captured docs/screenshots/wedding-guests.png and wedding-cheer.png"
