#!/usr/bin/env bash
# Launch SMAPI under Xvfb with the built mod and fixture save, run the in-game checks and fail on mod errors.
set -euo pipefail
cd "$(dirname "$0")/.."

if [ -z "${SQ_SMOKE_XVFB:-}" ]; then
  for attempt in $(seq 0 40); do
    n=$(( 200 + (($$ + attempt * 37) % 700) ))
    if [ -e "/tmp/.X${n}-lock" ] || [ -e "/tmp/.X11-unix/X${n}" ]; then continue; fi
    Xvfb ":${n}" -screen 0 "${SQ_SMOKE_SCREEN:-1600x900x24}" -nolisten tcp >/dev/null 2>&1 &
    xvfb_pid=$!
    for _ in $(seq 1 30); do
      if [ -S "/tmp/.X11-unix/X${n}" ] && kill -0 "$xvfb_pid" 2>/dev/null; then break; fi
      sleep 0.1
    done
    if [ -S "/tmp/.X11-unix/X${n}" ] && kill -0 "$xvfb_pid" 2>/dev/null; then
      trap 'kill "$xvfb_pid" 2>/dev/null || true' EXIT
      DISPLAY=":${n}" SQ_SMOKE_XVFB=1 "$0" "$@"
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

CACHE="$PWD/.cache/smoke"
MODS="$CACHE/mods"
DATA="$CACHE/sdv-data"
LOG="$CACHE/smoke.log"
FIFO="$CACHE/smoke-stdin"
SAVE_SLOT="CaptureFarm_424244"

rm -rf "$CACHE"
mkdir -p "$MODS/StardewQol" "$MODS/StardewQolCapture" "$DATA/StardewValley/Saves"
"$DOTNET" build StardewQol -c Release --nologo -v q -p:GamePath="$GAME_PATH"
"$DOTNET" build tests/capture/StardewQol.Capture -c Release --nologo -v q -p:GamePath="$GAME_PATH"
cp StardewQol/bin/Release/net6.0/StardewQol.dll StardewQol/manifest.json "$MODS/StardewQol/"
cp -a StardewQol/i18n StardewQol/assets "$MODS/StardewQol/"
cp tests/capture/StardewQol.Capture/bin/Release/net6.0/StardewQolCapture.dll \
  tests/capture/StardewQol.Capture/manifest.json "$MODS/StardewQolCapture/"
cp -a "tests/fixtures/save/$SAVE_SLOT" "$DATA/StardewValley/Saves/"

mkfifo "$FIFO"
setsid env SDL_AUDIODRIVER=dummy ALSOFT_DRIVERS=null XDG_CONFIG_HOME="$DATA" \
  SQ_MODE=smoke SQ_CAPTURE_SAVE="$SAVE_SLOT" \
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
if [ -n "$win" ]; then
  xdotool windowfocus "$win" 2>/dev/null || true
  sleep 1
fi

for _ in $(seq 1 240); do
  if grep -q "smoke complete" "$LOG" 2>/dev/null; then break; fi
  if ! kill -0 "$pid" 2>/dev/null; then break; fi
  sleep 1
done

if grep -E '\[Homestead Helper\] (ERROR|FATAL)|\[Homestead Helper Capture\].*(ERROR|failed)|smoke check failed' "$LOG"; then
  echo "smoke: SMAPI reported an error" >&2
  exit 1
fi
if ! grep -q "smoke complete" "$LOG"; then
  echo "smoke: game did not finish the checks" >&2
  tail -80 "$LOG" >&2
  exit 1
fi
echo "SMAPI smoke passed"
