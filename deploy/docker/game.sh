#!/bin/sh
set -eu

steam_root="${STEAM_ROOT:-$HOME/.steam/debian-installation}"
game="$steam_root/steamapps/common/Left 4 Dead 2"
runtime="$steam_root/steamapps/common/SteamLinuxRuntime/steam-runtime/run.sh"

if [ ! -x "$game/hl2.sh" ]; then
    echo "The game is not installed in $game." >&2
    exit 1
fi

if [ ! -x "$runtime" ]; then
    echo "The Steam Linux Runtime 1.0 is not installed in $steam_root/steamapps/common." >&2
    exit 1
fi

log="${XDG_RUNTIME_DIR:-/tmp}/game.log"

export SteamAppId=550
export SteamGameId=550

cd "$game"

if [ "$STREAM_GPU" = "1" ]; then
    exec vglrun "$runtime" ./hl2.sh -game left4dead2 -steam "$@" > "$log" 2>&1
fi

exec "$runtime" ./hl2.sh -game left4dead2 -steam "$@" > "$log" 2>&1
