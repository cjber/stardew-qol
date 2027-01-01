#!/usr/bin/env bash
# Rebuild every image in docs/screenshots from real game sessions on Xvfb: the main scenes (obsolete mod scanner,
# reminders, World Almanac, settings, facing lock), the Spirit's Eve candy hunt and a two-player LAN wedding.
# `capture.sh scanner` photographs only the title screen scanner, into .cache/scanner-shots and never the gallery. Set
# SQ_CAPTURE_SCREEN=1280x720x24 to check it on a narrow screen.
set -euo pipefail
cd "$(dirname "$0")/.."

export SQ_CAPTURE_SCREEN="${SQ_CAPTURE_SCREEN:-1600x900x24}"
if [ -z "${SQ_CAPTURE_XVFB:-}" ]; then
  for attempt in $(seq 0 40); do
    n=$(( 200 + (($$ + attempt * 37) % 700) ))
    if [ -e "/tmp/.X${n}-lock" ] || [ -e "/tmp/.X11-unix/X${n}" ]; then continue; fi
    Xvfb ":${n}" -screen 0 "$SQ_CAPTURE_SCREEN" -nolisten tcp >/dev/null 2>&1 &
    xvfb_pid=$!
    for _ in $(seq 1 30); do
      if [ -S "/tmp/.X11-unix/X${n}" ] && kill -0 "$xvfb_pid" 2>/dev/null; then break; fi
      sleep 0.1
    done
    if [ -S "/tmp/.X11-unix/X${n}" ] && kill -0 "$xvfb_pid" 2>/dev/null; then
      # The inner run is a background child so a signal reaches this shell at once: forward it, then stop Xvfb.
      child=""
      cleanup_outer() {
        if [ -n "$child" ]; then kill -TERM "$child" 2>/dev/null || true; wait "$child" 2>/dev/null || true; fi
        kill "$xvfb_pid" 2>/dev/null || true
        wait "$xvfb_pid" 2>/dev/null || true
      }
      trap cleanup_outer EXIT
      trap 'exit 130' INT
      trap 'exit 143' TERM
      DISPLAY=":${n}" SQ_CAPTURE_XVFB=1 "$0" "$@" &
      child=$!
      status=0
      wait "$child" || status=$?
      child=""
      exit $status
    fi
    kill "$xvfb_pid" 2>/dev/null || true
    wait "$xvfb_pid" 2>/dev/null || true
  done
  echo "could not start Xvfb" >&2
  exit 1
fi

GAME_PATH="${GAME_PATH:-$HOME/.local/share/Steam/steamapps/common/Stardew Valley}"
if [ -x "$HOME/.dotnet/dotnet" ] && ! command -v dotnet >/dev/null 2>&1; then
  export PATH="$HOME/.dotnet:$PATH"
fi
export DOTNET_CLI_HOME="${DOTNET_CLI_HOME:-$HOME}"
DOTNET="$(command -v dotnet)"
if [ ! -x "$GAME_PATH/StardewModdingAPI" ]; then
  echo "Stardew Valley with SMAPI not found at '$GAME_PATH' (set GAME_PATH)." >&2
  exit 1
fi

CACHE="$PWD/.cache"
MODS="$CACHE/mods"
DATA="$CACHE/sdv-data"
GMCM="$CACHE/gmcm/GenericModConfigMenu"
SHOTS="$CACHE/capture-shots"
if [ "${1:-}" = scanner ]; then SHOTS="$CACHE/scanner-shots"; fi
IFS=x read -r WIDTH HEIGHT _ <<< "$SQ_CAPTURE_SCREEN"
SCREEN="${SQ_WEDDING_SCREEN:-1600x900x24}"
# The gallery, in store order. Each name is written by one stage below.
GALLERY=(candy-lead reminder-popup reminders-menu facing-lock farm-briefing world-almanac candy-hunt-hud candy-villager-wish candy-finale
  wedding-guests obsolete-scanner gmcm-settings)

for project in StardewQol tests/capture/StardewQol.Capture tests/capture/StardewQol.CandyCapture tests/capture/StardewQol.WeddingCapture; do
  "$DOTNET" build "$project" -c Release --nologo -v q -p:GamePath="$GAME_PATH"
done

if [ -d "$GAME_PATH/Mods/GenericModConfigMenu" ] && [ -f "$GAME_PATH/Mods/GenericModConfigMenu/GenericModConfigMenu.dll" ]; then
  rm -rf "$GMCM"
  mkdir -p "$GMCM"
  cp -a "$GAME_PATH/Mods/GenericModConfigMenu/." "$GMCM/"
elif [ ! -f "$GMCM/GenericModConfigMenu.dll" ]; then
  GMCM_COMMIT="c1f7c3f8d8ce6e4d79425ab97ac011008883553d"
  GMCM_SRC="$CACHE/gmcm-src"
  rm -rf "$GMCM_SRC" "$GMCM"
  mkdir -p "$GMCM_SRC" "$GMCM"
  git -C "$GMCM_SRC" init -q
  git -C "$GMCM_SRC" remote add origin https://github.com/spacechase0/StardewValleyMods.git
  git -C "$GMCM_SRC" fetch -q --depth 1 origin "$GMCM_COMMIT"
  git -C "$GMCM_SRC" checkout -q FETCH_HEAD
  (cd "$GMCM_SRC/shared" && ln -sfn APIs SpaceShared.Mods/apis && ln -sfn UI SpaceShared.Mods/ui && ln -sfn ContentAssets SpaceShared.SourceGen/contentassets && ln -sfn Content SpaceShared.SourceGen/content)
  "$DOTNET" build "$GMCM_SRC/framework/GenericModConfigMenu/GenericModConfigMenu.csproj" -c Release --nologo -v q -clp:ErrorsOnly \
    -p:GamePath="$GAME_PATH" -p:SolutionDir="$GMCM_SRC/"
  cp "$GMCM_SRC/framework/GenericModConfigMenu/manifest.json" \
    "$GMCM_SRC/framework/GenericModConfigMenu/bin/Release/GenericModConfigMenu.dll" \
    "$GMCM/"
  cp -a "$GMCM_SRC/framework/GenericModConfigMenu/i18n" "$GMCM_SRC/framework/GenericModConfigMenu/assets" "$GMCM/"
fi

rm -rf "$SHOTS"
mkdir -p "$SHOTS"

game_pid=""
farm_pid=""
fifo=""
stop_games() {
  exec 3>&- 2>/dev/null || true
  for pid in "$@"; do
    if [ -n "$pid" ]; then kill -TERM -- "-$pid" 2>/dev/null || true; fi
  done
  sleep 1
  for pid in "$@"; do
    if [ -n "$pid" ]; then kill -KILL -- "-$pid" 2>/dev/null || true; fi
  done
  if [ -n "$fifo" ]; then rm -f "$fifo"; fi
}
trap 'stop_games "$game_pid" "$farm_pid"' EXIT
trap 'exit 130' INT
trap 'exit 143' TERM

prepare_profile() {
  mkdir -p "$1/StardewValley"
  # Use borderless mode so the game renders at the Xvfb window size instead of the 1280x720 default.
  printf '<StartupPreferences><windowMode>1</windowMode></StartupPreferences>\n' \
    > "$1/StardewValley/startup_preferences"
}

# stage_mods <capture mod name> <capture project folder>: a clean Mods folder and an empty data folder; each capture mod makes its own new game.
stage_mods() {
  rm -rf "$MODS" "$DATA"
  mkdir -p "$MODS/StardewQol" "$MODS/$1"
  prepare_profile "$DATA"
  cp StardewQol/bin/Release/net6.0/StardewQol.dll StardewQol/manifest.json "$MODS/StardewQol/"
  cp -a StardewQol/i18n StardewQol/assets "$MODS/StardewQol/"
  cp "tests/capture/$2/bin/Release/net6.0/$1.dll" "tests/capture/$2/manifest.json" "$MODS/$1/"
}

# run_game <log> <error pattern> <env assignments...>: start the game, place its window, wait for "capture complete".
run_game() {
  local log="$1" pattern="$2"
  shift 2
  fifo="$CACHE/capture-stdin"
  rm -f "$log" "$fifo"
  mkfifo "$fifo"
  setsid env HOME="$DATA" SDL_AUDIODRIVER=dummy ALSOFT_DRIVERS=null XDG_CONFIG_HOME="$DATA" "$@" \
    "$GAME_PATH/StardewModdingAPI" --mods-path "$MODS" < "$fifo" > "$log" 2>&1 &
  game_pid=$!
  exec 3>"$fifo"

  local win="" candidate
  for _ in $(seq 1 240); do
    candidate=$(xdotool search --onlyvisible --name 'Stardew Valley' 2>/dev/null | head -1 || true)
    if [ -n "$candidate" ] \
      && xdotool windowmove "$candidate" 0 0 2>/dev/null \
      && xdotool windowsize "$candidate" "$WIDTH" "$HEIGHT" 2>/dev/null; then
      win="$candidate"
      break
    fi
    if ! kill -0 "$game_pid" 2>/dev/null; then break; fi
    sleep 1
  done
  if [ -z "$win" ]; then
    echo "capture: game window did not appear" >&2
    tail -60 "$log" >&2
    exit 1
  fi
  xdotool windowfocus "$win" 2>/dev/null || true
  sleep 2
  # Park the pointer on the empty left edge: nothing there shows a hover tooltip or the energy readout.
  xdotool mousemove 4 450 2>/dev/null || true

  for _ in $(seq 1 900); do
    if grep -q "capture complete" "$log" 2>/dev/null; then break; fi
    if ! kill -0 "$game_pid" 2>/dev/null; then break; fi
    sleep 1
  done
  if grep -E "$pattern" "$DATA/StardewValley/ErrorLogs/SMAPI-latest.txt"; then
    echo "capture: SMAPI reported an error" >&2
    exit 1
  fi
  if ! grep -q "capture complete" "$log"; then
    echo "capture: game did not finish the capture sequence" >&2
    tail -80 "$log" >&2
    exit 1
  fi
  stop_games "$game_pid"
  game_pid=""
  fifo=""
}

# fake_mod <folder> <name> <unique ID>: a stand-in install for the scanner to flag.
fake_mod() {
  mkdir -p "$MODS/$1"
  printf '{ "Name": "%s", "Author": "Example", "Version": "1.0.0", "Description": "Stand-in for the scanner capture.", "UniqueID": "%s", "EntryDll": "%s.dll" }\n' "$2" "$3" "$1" > "$MODS/$1/manifest.json"
}

# Stage 1: the obsolete mod scanner on the title screen, then reminders, almanac, facing lock and settings in a new farm.
stage_mods StardewQolCapture StardewQol.Capture
mkdir -p "$MODS/GenericModConfigMenu"
cp -a "$GMCM/." "$MODS/GenericModConfigMenu/"
# SMAPI's own list marks the first four obsolete and names the second Custom Localization ID as replaced by the first.
fake_mod AnimalMoodFix "Animal Mood Fix" GPeters-AnimalMoodFix
fake_mod BeeHouseFix "Bee House Flower Range Fix" kirbylink.beehousefix
fake_mod ColoredChests "Colored Chests" 4befde5c-731c-4853-8e4b-c5cdf946805f
fake_mod CustomLocalization "Custom Localization" ZaneYork.CustomLocalization
fake_mod OldLocalization "Custom Localization (old)" SMAPI.CustomLocalization
if [ "${1:-}" = scanner ]; then
  run_game "$CACHE/capture-scanner.log" '(ERROR|FATAL) Homestead Helper' \
    SQ_MODE=scanner SQ_CAPTURE_OUT="$SHOTS"
  echo "Captured $SHOTS/obsolete-scanner.png"
  exit 0
fi
run_game "$CACHE/capture.log" '(ERROR|FATAL) Homestead Helper' \
  SQ_MODE=capture SQ_CAPTURE_OUT="$SHOTS"

# Stage 2: the Spirit's Eve candy hunt in Pelican Town.
stage_mods StardewQolCandyCapture StardewQol.CandyCapture
run_game "$CACHE/capture-candy.log" '(ERROR|FATAL) Homestead Helper' \
  SQ_CAPTURE_OUT="$SHOTS"

# Stage 3: a two-player LAN wedding. Each game instance gets its own Xvfb so the two windows never overlap.
WED="$CACHE/wedding"
rm -rf "$MODS" "$DATA" "$WED"
mkdir -p "$MODS/StardewQol" "$MODS/StardewQolWeddingCapture" "$WED"
prepare_profile "$DATA/host"
prepare_profile "$DATA/farm"
cp StardewQol/bin/Release/net6.0/StardewQol.dll StardewQol/manifest.json "$MODS/StardewQol/"
cp -a StardewQol/i18n StardewQol/assets "$MODS/StardewQol/"
cp tests/capture/StardewQol.WeddingCapture/bin/Release/net6.0/StardewQolWeddingCapture.dll \
  tests/capture/StardewQol.WeddingCapture/manifest.json "$MODS/StardewQolWeddingCapture/"
HOST_LOG="$WED/host.log"
FARM_LOG="$WED/farm.log"
fifo="$WED/stdin"
mkfifo "$fifo"
setsid xvfb-run -n $((300 + RANDOM % 600)) -a -s "-screen 0 $SCREEN" env \
  HOME="$DATA/host" SDL_AUDIODRIVER=dummy ALSOFT_DRIVERS=null XDG_CONFIG_HOME="$DATA/host" \
  SQ_WEDDING_ROLE=host SQ_WEDDING_OUT="$SHOTS" \
  "$GAME_PATH/StardewModdingAPI" --mods-path "$MODS" < "$fifo" > "$HOST_LOG" 2>&1 &
game_pid=$!
exec 3>"$fifo"
for _ in $(seq 1 600); do
  if grep -q "hosted world ready" "$HOST_LOG" 2>/dev/null; then break; fi
  if ! kill -0 "$game_pid" 2>/dev/null; then break; fi
  sleep 1
done
if ! grep -q "hosted world ready" "$HOST_LOG" 2>/dev/null; then
  echo "capture: wedding host did not create its world" >&2
  tail -40 "$HOST_LOG" >&2
  exit 1
fi
sleep 3
setsid xvfb-run -n $((300 + RANDOM % 600)) -a -s "-screen 0 $SCREEN" env \
  HOME="$DATA/farm" SDL_AUDIODRIVER=dummy ALSOFT_DRIVERS=null XDG_CONFIG_HOME="$DATA/farm" \
  SQ_WEDDING_ROLE=farm SQ_WEDDING_OUT="$SHOTS" \
  "$GAME_PATH/StardewModdingAPI" --mods-path "$MODS" < "$fifo" > "$FARM_LOG" 2>&1 &
farm_pid=$!
for _ in $(seq 1 600); do
  if grep -q "capture complete" "$HOST_LOG" 2>/dev/null; then break; fi
  if grep -q "wedding ended before all captures" "$HOST_LOG" 2>/dev/null; then break; fi
  if ! kill -0 "$game_pid" 2>/dev/null || ! kill -0 "$farm_pid" 2>/dev/null; then break; fi
  sleep 1
done
if grep -E '(ERROR|FATAL) Homestead Helper' "$DATA/host/StardewValley/ErrorLogs/SMAPI-latest.txt" "$DATA/farm/StardewValley/ErrorLogs/SMAPI-latest.txt"; then
  echo "capture: wedding SMAPI reported an error" >&2
  exit 1
fi
if ! grep -q "capture complete" "$HOST_LOG"; then
  echo "capture: wedding did not finish the capture sequence" >&2
  tail -60 "$HOST_LOG" >&2
  echo "farm log:" >&2
  tail -20 "$FARM_LOG" >&2
  exit 1
fi
stop_games "$game_pid" "$farm_pid"
game_pid=""
farm_pid=""
fifo=""

python3 - "$SHOTS" "${GALLERY[@]}" <<'PY'
import sys
from pathlib import Path
from PIL import Image, ImageStat

shots = Path(sys.argv[1])
for name in sys.argv[2:]:
    path = shots / f"{name}.png"
    if not path.exists():
        raise SystemExit(f"capture: missing {path.name}")
    image = Image.open(path).convert("RGB")
    if image.size != (1600, 900):
        raise SystemExit(f"{path}: unexpected size {image.size}")
    brightness = sum(ImageStat.Stat(image).mean) / 3
    stddev = ImageStat.Stat(image.convert("L")).stddev[0]
    if brightness < 45 or stddev < 8:
        raise SystemExit(f"{path}: too dark or blank (mean {brightness:.1f}, std {stddev:.1f})")
    print(f"{name}.png: 1600x900 mean brightness {brightness:.1f} std {stddev:.1f}")
PY

mkdir -p docs/screenshots
for name in "${GALLERY[@]}"; do
  cp "$SHOTS/$name.png" "docs/screenshots/$name.png"
done
echo "Captured docs/screenshots"
