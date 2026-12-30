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

# The game only reads these from its video file, never from the command line.
video="$game/left4dead2/cfg/video.txt"

if [ -f "$video" ]; then
    for setting in ${GAME_VIDEO_SETTINGS:-}; do
        name="${setting%%=*}"
        value="${setting#*=}"

        sed --in-place --regexp-extended "s/^([[:space:]]*\"setting\.$name\"[[:space:]]+)\"[^\"]*\"/\\1\"$value\"/" "$video"
    done
fi

# The HUD reads what the game writes here, and the game would go on adding to the file of the last match.
rm -f "$game/left4dead2/console.log"

set -- "$runtime" ./hl2.sh -game left4dead2 -steam "$@"

if [ "$STREAM_GPU" = "1" ]; then
    set -- vglrun "$@"
fi

exec "$@" > "$log" 2>&1
