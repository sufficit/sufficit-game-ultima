#!/usr/bin/env bash
# The default renderer of a published site (tests/WorldCollisionE2E, scenario renderer-default): opened without
# ?renderer=, the game page starts the Sufficit.Graphics scene and asks for none of the Babylon.js scene files;
# without a WebGPU adapter it reloads onto Babylon.js; ?renderer=babylon, render=main and gpu=0 keep Babylon.js.
# Then scenario scene-first: a catalog with no terrain opens its default scene from the first page.
# CI passes its published wwwroot so the check exercises the deployable artifact. With no argument, the site is
# published first. Software rendering: the scenario needs no WebGPU.
set -euo pipefail
cd "$(dirname "$0")/.."
work=$(mktemp -d)
web_pid=
cleanup() {
    if [[ -n "$web_pid" ]]; then
        kill "$web_pid" 2>/dev/null || true
        wait "$web_pid" 2>/dev/null || true
    fi
    rm -rf "$work"
}
trap cleanup EXIT
if [[ $# -eq 0 ]]; then
    bash scripts/build-models.sh
    bash scripts/build-assets.sh
    bash scripts/build-terrain.sh
    dotnet publish src/Ultima.csproj -c Release -o "$work/site"
    site="$work/site/wwwroot"
else
    site=$(realpath "$1")
fi
test -f "$site/index.html"
python3 -u -m http.server 0 --bind 127.0.0.1 --directory "$site" >"$work/http.log" 2>&1 &
web_pid=$!
for attempt in {1..50}; do
    port=$(sed -n 's/^Serving HTTP on 127.0.0.1 port \([0-9]*\).*/\1/p' "$work/http.log")
    [[ -n "$port" ]] && break
    sleep .1
done
test -n "$port"
export ULTIMA_SITE="http://127.0.0.1:$port/" ULTIMA_MODE=worker
export ULTIMA_CHROMIUM="${ULTIMA_CHROMIUM:-$(command -v google-chrome || command -v chromium)}"
export ULTIMA_CHROMIUM_ARGS="${ULTIMA_CHROMIUM_ARGS:---no-sandbox --use-angle=swiftshader --enable-unsafe-swiftshader}"
dotnet run --project tests/WorldCollisionE2E -c Release -- renderer-default
dotnet run --project tests/WorldCollisionE2E -c Release --no-build -- scene-first
