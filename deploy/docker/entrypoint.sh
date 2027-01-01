#!/bin/sh
set -eu

export XDG_RUNTIME_DIR="${XDG_RUNTIME_DIR:-/tmp/runtime-stream}"
mkdir -p "$XDG_RUNTIME_DIR"
chmod 700 "$XDG_RUNTIME_DIR"

display_number="${DISPLAY#:}"

# A container that is started again keeps the files of its last run. The sound server takes its old process file for a server that is running and does not start, and the old socket of the screen would pass for a screen that is up.
rm -rf "$XDG_RUNTIME_DIR/pulse"
rm -f "/tmp/.X${display_number}-lock" "/tmp/.X11-unix/X${display_number}"

Xvfb "$DISPLAY" -screen 0 "${SCREEN_WIDTH}x${SCREEN_HEIGHT}x24" -nolisten tcp &

attempts=0
until [ -S "/tmp/.X11-unix/X${display_number}" ]; do
    attempts=$((attempts + 1))
    if [ "$attempts" -gt 50 ]; then
        echo "The screen did not start." >&2
        exit 1
    fi
    sleep 0.2
done

pulseaudio --daemonize=yes --exit-idle-time=-1
pactl load-module module-null-sink sink_name=stream > /dev/null
pactl set-default-sink stream

if [ -n "${VNC_PASSWORD:-}" ]; then
    x11vnc -storepasswd "$VNC_PASSWORD" "$XDG_RUNTIME_DIR/vnc.pass" > /dev/null
    x11vnc -display "$DISPLAY" -rfbauth "$XDG_RUNTIME_DIR/vnc.pass" -rfbport 5900 -localhost -forever -shared -quiet -bg
    websockify --web /usr/share/novnc 6080 localhost:5900 > /dev/null 2>&1 &
fi

unset VNC_PASSWORD

if [ "$STREAM_STEAM" = "1" ]; then
    (
        # The program reads these names in any letter case, so Steam must lose them in any case too.
        for name in $(env | sed -n "s/^\([Ss][Tt][Rr][Ee][Aa][Mm]__[^=]*\)=.*/\1/p"); do
            unset "$name"
        done

        exec steam -silent > /dev/null 2>&1
    ) &
fi

exec dotnet /app/L4D2MatchStream.dll --SettingsFile=/etc/match-stream/appsettings.json "$@"
