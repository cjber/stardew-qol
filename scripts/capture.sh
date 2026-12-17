#!/usr/bin/env bash
# Rebuild docs/screenshots from a real game session on Xvfb.
set -euo pipefail
cd "$(dirname "$0")/.."

if [ -z "${SQ_CAPTURE_XVFB:-}" ]; then
  for attempt in $(seq 0 40); do
    n=$(( 200 + (($$ + attempt * 37) % 700) ))
    if [ -e "/tmp/.X${n}-lock" ] || [ -e "/tmp/.X11-unix/X${n}" ]; then continue; fi
    Xvfb ":${n}" -screen 0 "${SQ_CAPTURE_SCREEN:-1600x900x24}" -nolisten tcp >/dev/null 2>&1 &
    xvfb_pid=$!
    for _ in $(seq 1 30); do
      if [ -S "/tmp/.X11-unix/X${n}" ] && kill -0 "$xvfb_pid" 2>/dev/null; then break; fi
      sleep 0.1
    done
    if [ -S "/tmp/.X11-unix/X${n}" ] && kill -0 "$xvfb_pid" 2>/dev/null; then
      trap 'kill "$xvfb_pid" 2>/dev/null || true' EXIT
      DISPLAY=":${n}" SQ_CAPTURE_XVFB=1 "$0" "$@"
      status=$?
      kill "$xvfb_pid" 2>/dev/null || true
      wait "$xvfb_pid" 2>/dev/null || true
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
LOG="$CACHE/capture.log"
FIFO="$CACHE/capture-stdin"
SAVE_SLOT="CaptureFarm_424244"

"$DOTNET" build StardewQol -c Release --nologo -v q -p:GamePath="$GAME_PATH"
"$DOTNET" build tests/capture/StardewQol.Capture -c Release --nologo -v q -p:GamePath="$GAME_PATH"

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

rm -rf "$MODS" "$DATA" "$SHOTS"
mkdir -p "$MODS/StardewQol" "$MODS/StardewQolCapture" "$MODS/GenericModConfigMenu" \
  "$DATA/StardewValley/Saves" "$SHOTS"
cp StardewQol/bin/Release/net6.0/StardewQol.dll StardewQol/manifest.json "$MODS/StardewQol/"
cp -a StardewQol/i18n StardewQol/assets "$MODS/StardewQol/"
cp tests/capture/StardewQol.Capture/bin/Release/net6.0/StardewQolCapture.dll \
  tests/capture/StardewQol.Capture/manifest.json "$MODS/StardewQolCapture/"
cp -a "$GMCM/." "$MODS/GenericModConfigMenu/"
cp -a "tests/fixtures/save/$SAVE_SLOT" "$DATA/StardewValley/Saves/"

rm -f "$LOG" "$FIFO"
mkfifo "$FIFO"

setsid env SDL_AUDIODRIVER=dummy ALSOFT_DRIVERS=null XDG_CONFIG_HOME="$DATA" \
  SQ_MODE=capture SQ_CAPTURE_SAVE="$SAVE_SLOT" SQ_CAPTURE_OUT="$SHOTS" \
  "$GAME_PATH/StardewModdingAPI" --mods-path "$MODS" < "$FIFO" > "$LOG" 2>&1 &
pid=$!
exec 3>"$FIFO"
cleanup() {
  exec 3>&- 2>/dev/null || true
  if kill -0 "$pid" 2>/dev/null; then
    kill -TERM -- "-$pid" 2>/dev/null || true
    sleep 1
    kill -KILL -- "-$pid" 2>/dev/null || true
  fi
  rm -f "$FIFO"
}
trap cleanup EXIT INT TERM

win=""
for _ in $(seq 1 60); do
  candidate=$(xdotool search --onlyvisible --name 'Stardew Valley' 2>/dev/null | head -1 || true)
  if [ -n "$candidate" ] \
    && xdotool windowmove "$candidate" 0 0 2>/dev/null \
    && xdotool windowsize "$candidate" 1600 900 2>/dev/null; then
    win="$candidate"
    break
  fi
  if ! kill -0 "$pid" 2>/dev/null; then break; fi
  sleep 1
done
if [ -z "$win" ]; then
  echo "capture: game window did not appear" >&2
  tail -60 "$LOG" >&2
  exit 1
fi
xdotool windowfocus "$win" 2>/dev/null || true
sleep 2
xdotool mousemove 1580 890 2>/dev/null || true

for _ in $(seq 1 300); do
  if grep -q "capture complete" "$LOG" 2>/dev/null; then break; fi
  if ! kill -0 "$pid" 2>/dev/null; then break; fi
  sleep 1
done

if grep -E '\[Homestead Helper\] (ERROR|FATAL)|\[Homestead Helper Capture\].*(failed|Exception|ERROR)' "$LOG"; then
  echo "capture: SMAPI reported an error" >&2
  exit 1
fi
if ! grep -q "capture complete" "$LOG"; then
  echo "capture: game did not finish the capture sequence" >&2
  tail -80 "$LOG" >&2
  exit 1
fi

python3 - "$SHOTS" <<'PY'
import sys
from pathlib import Path
from PIL import Image, ImageStat

shots = Path(sys.argv[1])
for name in ("reminder-popup", "reminders-menu", "facing-lock", "world-almanac", "gmcm-settings"):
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
for name in reminder-popup reminders-menu facing-lock world-almanac gmcm-settings; do
  cp "$SHOTS/$name.png" "docs/screenshots/$name.png"
done
echo "Captured docs/screenshots"
