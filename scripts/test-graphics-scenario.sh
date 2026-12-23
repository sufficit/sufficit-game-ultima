#!/usr/bin/env bash
# One browser scenario (tests/WorldCollisionE2E) on the Sufficit.Graphics scene of a published site, with WebGPU
# emulated by SwiftShader: it checks behaviour, not speed or a real graphics card.
# usage: test-graphics-scenario.sh <wwwroot> <scenario>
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
site=$(realpath "$1")
scenario=$2
test -f "$site/index.html"
python3 -u -m http.server 0 --bind 127.0.0.1 --directory "$site" >"$work/http.log" 2>&1 &
web_pid=$!
for attempt in {1..50}; do
    port=$(sed -n 's/^Serving HTTP on 127.0.0.1 port \([0-9]*\).*/\1/p' "$work/http.log")
    [[ -n "$port" ]] && break
    sleep .1
done
test -n "$port"
export ULTIMA_SITE="http://127.0.0.1:$port/" ULTIMA_MODE=worker ULTIMA_RENDERER=graphics
export ULTIMA_WAIT_TRIES="${ULTIMA_WAIT_TRIES:-960}"
export ULTIMA_CHROMIUM="${ULTIMA_CHROMIUM:-$(command -v google-chrome || command -v chromium)}"
export ULTIMA_CHROMIUM_ARGS="${ULTIMA_CHROMIUM_ARGS:---no-sandbox --enable-unsafe-webgpu --enable-features=Vulkan --use-vulkan=swiftshader --use-webgpu-adapter=swiftshader}"
dotnet run --project tests/WorldCollisionE2E -c Release -- "$scenario"
