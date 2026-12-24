#!/bin/bash
# Brings the servers that are running on this machine to the image that was just published.
# A server that is on air is left alone until its broadcast ends.
set -euo pipefail

source="$(cd "$(dirname "$0")" && pwd)"
directory="${STREAM_DIRECTORY:-$HOME/l4d2-match-stream}"
image_source="org.opencontainers.image.source=https://github.com/altair-sossai/l4d2-match-stream"
wait_seconds=60

if [ ! -d "$directory" ]; then
    echo "The folder $directory does not exist on this machine."
    exit 1
fi

cp "$source/docker-compose.yml" "$directory/docker-compose.yml"

cd "$directory"

docker compose pull

for service in $(docker compose ps --status running --services); do
    while docker compose exec -T "$service" sh -c "pgrep -x hl2_linux > /dev/null || pgrep -x ffmpeg > /dev/null"; do
        echo "$service is on air. Waiting for the broadcast to end."
        sleep "$wait_seconds"
    done

    docker compose up -d "$service"
done

docker image prune --force --filter "label=$image_source"
