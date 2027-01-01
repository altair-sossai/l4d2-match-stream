#!/usr/bin/env bash
set -euo pipefail

# The compiler the committed plugins are built with, pinned by its checksum. The pipelines take it with this script, so
# the check that reports on GitHub and the one that lets a plugin reach the game servers compile with the same program.
build="1.12.0.7260"
package="sourcemod-1.12.0-git7260-linux.tar.gz"
sha256="b01719e6143bc7d5bb63aae8086d031574da6ef838f041ba4b8ab72c8c75b888"

root="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
target="$root/.sourcemod"

mkdir -p "$target"
curl --fail --silent --show-error --location "https://github.com/alliedmodders/sourcemod/releases/download/$build/$package" --output "$target/$package"
echo "$sha256  $target/$package" | sha256sum --check
tar -xzf "$target/$package" -C "$target" addons/sourcemod/scripting
rm "$target/$package"
chmod +x "$target/addons/sourcemod/scripting/spcomp64"

echo "SourceMod $build is in plugins/.sourcemod"
