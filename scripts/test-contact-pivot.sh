#!/usr/bin/env bash
# With no arguments, regenerate the release catalogs and publish an isolated replay site.
# CI passes its existing published wwwroot so the replay exercises the deployable artifact.
# Set ULTIMA_PIVOT_MODE to main or worker to replay a single renderer mode.
# Set ULTIMA_PIVOT_SCENARIO=contact-pivot-timing for three paired GPU timing runs per mode.
set -euo pipefail
cd "$(dirname "$0")/.."
case "${ULTIMA_PIVOT_MODE:-both}" in
    both) modes=(main worker) ;;
    main|worker) modes=("$ULTIMA_PIVOT_MODE") ;;
    *) echo "ULTIMA_PIVOT_MODE must be both, main, or worker" >&2; exit 2 ;;
esac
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
test -s "$site/assets/prop.log.glb"
test -s "$site/models/models.json"
python3 -u -m http.server 0 --bind 127.0.0.1 --directory "$site" >"$work/http.log" 2>&1 &
web_pid=$!
for attempt in {1..50}; do
    port=$(sed -n 's/^Serving HTTP on 127.0.0.1 port \([0-9]*\).*/\1/p' "$work/http.log")
    [[ -n "$port" ]] && break
    sleep .1
done
test -n "$port"
export ULTIMA_SITE="http://127.0.0.1:$port/" ULTIMA_RENDERER=babylon
export ULTIMA_CHROMIUM="${ULTIMA_CHROMIUM:-$(command -v google-chrome || command -v chromium)}"
export ULTIMA_CHROMIUM_ARGS="${ULTIMA_CHROMIUM_ARGS:---no-sandbox --use-angle=swiftshader --enable-unsafe-swiftshader}"
dotnet build tests/WorldCollisionE2E -c Release
for mode in "${modes[@]}"; do
    ULTIMA_MODE="$mode" dotnet run --no-build --project tests/WorldCollisionE2E -c Release -- "${ULTIMA_PIVOT_SCENARIO:-contact-pivot}"
done
