#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")"
project=$PWD
if [[ -f .dev.env ]]; then source .dev.env; fi
game=${GIGABONK_GAME:-${GAME:-}}
bottle=${GIGABONK_BOTTLE:-${BOTTLE:-}}
wine=${CROSSOVER_WINE:-/Applications/CrossOver.app/Contents/SharedSupport/CrossOver/bin/wine}
action=${1:-run}

require_game() {
  if [[ ! -f "$game/Megabonk.exe" ]]; then
    echo "Set GIGABONK_GAME or configure .dev.env to point at the folder containing Megabonk.exe." >&2
    exit 2
  fi
}
build_plugin() {
  dotnet build src/Core -c Release -p:UseSharedCompilation=false "-p:GamePath=$game"
}
build_setup() {
  build_plugin
  dotnet build src/Setup -c Release -p:UseSharedCompilation=false
  cp src/Setup/bin/Release/net472/GigaBonkSetup.exe dist/
}
run_dev() {
  dotnet build src/Dev -c Release -p:UseSharedCompilation=false
  dotnet src/Dev/bin/Release/net10.0/GigaBonk.Dev.dll "$game" "$@"
}
deploy() {
  require_game
  if pgrep -if '(^|[/\\ ])megabonk[.]exe( |$)' >/dev/null 2>&1; then
    echo 'Close MegaBonk before deploying.' >&2
    exit 1
  fi
  build_plugin
  if [[ -n "${BEPINEX_PACK:-}" ]]; then
    run_dev dist/GigaBonk.dll "$BEPINEX_PACK"
  else
    run_dev dist/GigaBonk.dll
  fi
}
launch() {
  require_game
  if [[ ! -x "$wine" || -z "$bottle" ]]; then
    echo "Set GIGABONK_BOTTLE and check your CrossOver installation." >&2
    exit 2
  fi
  cd "$game"
  # CrossOver clears inherited WINEDLLOVERRIDES before it starts Wine.
  local overrides="winhttp=n,b${WINEDLLOVERRIDES:+;$WINEDLLOVERRIDES}"
  if [[ "$action" == probe ]]; then
    local effective
    effective=$("$wine" --bottle "$bottle" --no-update --dll "$overrides" --ux-app /usr/bin/printenv WINEDLLOVERRIDES)
    [[ "$effective" == "$overrides" ]] || { echo "CrossOver ignored the loader override." >&2; exit 1; }
    echo "CrossOver confirmed $effective in $bottle"
    return
  fi
  echo "Launching with BepInEx. Check ./dev.sh logs for GigaBonk startup."
  exec "$wine" --bottle "$bottle" --dll "$overrides" "$game/Megabonk.exe"
}
case "$action" in
  build) build_plugin ;;
  setup) build_setup ;;
  check) require_game; run_dev ;;
  test|release)
    build_setup
    dotnet run --project tests -c Release -p:UseSharedCompilation=false -- "$project/dist"
    if [[ "$action" == release ]]; then python3 build/package.py; fi
    ;;
  deploy) deploy ;;
  run) deploy; launch ;;
  launch|probe) launch ;;
  logs) require_game; exec tail -n 100 -F "$game/BepInEx/LogOutput.log" ;;
  *) echo 'Usage: ./dev.sh [run|build|deploy|launch|probe|logs|setup|check|test|release]' >&2; exit 2 ;;
esac
