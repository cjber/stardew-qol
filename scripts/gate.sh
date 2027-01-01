#!/usr/bin/env bash
# Run the tests, build the mod and run its game tests (both need a local Stardew Valley install), package dist/ and run the SMAPI smoke.
set -euo pipefail
cd "$(dirname "$0")/.."

if [ -z "${DOTNET_ROOT:-}" ] && [ -n "${HOME:-}" ] && [ -x "$HOME/.dotnet/dotnet" ]; then
  export DOTNET_ROOT="$HOME/.dotnet"
fi
if [ -n "${DOTNET_ROOT:-}" ]; then
  export PATH="$DOTNET_ROOT:$PATH"
fi
export DOTNET_CLI_TELEMETRY_OPTOUT=1

dotnet test tests/StardewQol.Tests --nologo -v quiet

if [ "${SKIP_MOD_BUILD:-0}" = "1" ]; then
  echo "Skipping mod build (SKIP_MOD_BUILD=1)"
  exit 0
fi

build_args=()
if [ -n "${GAME_PATH:-}" ]; then
  build_args+=(-p:GamePath="$GAME_PATH")
fi
dotnet build StardewQol -c Release --nologo -v quiet "${build_args[@]}"
dotnet test tests/StardewQol.GameTests --nologo -v quiet "${build_args[@]}"
scripts/package.sh

if [ "${SKIP_SMOKE:-0}" = "1" ]; then
  echo "Skipping SMAPI smoke (SKIP_SMOKE=1)"
else
  scripts/smoke.sh
fi
