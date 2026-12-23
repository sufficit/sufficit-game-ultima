#!/usr/bin/env bash
set -euo pipefail

root=$(cd "$(dirname "$0")/.." && pwd)
site=$(realpath "${1:?Pass the published wwwroot directory}")
scenario=${2:-guardian-turn-acceptance}
test -s "$site/index.html"
cd "$root"

test_dir=$(mktemp -d)
api_pid=
web_pid=
cleanup() {
    if [[ -n "$api_pid" ]]; then kill "$api_pid" 2>/dev/null || true; fi
    if [[ -n "$web_pid" ]]; then kill "$web_pid" 2>/dev/null || true; fi
    if [[ -n "$api_pid" ]]; then wait "$api_pid" 2>/dev/null || true; fi
    if [[ -n "$web_pid" ]]; then wait "$web_pid" 2>/dev/null || true; fi
    if [[ "$1" -ne 0 ]]; then tail -n 30 "$test_dir/api.log" "$test_dir/web.log" || true; fi
    rm -rf -- "$test_dir"
}
trap 'cleanup "$?"' EXIT

dotnet build app/UltimaServer.csproj -c Release --nologo
ASPNETCORE_URLS=http://127.0.0.1:0 ULTIMA_DATA_DIR="$test_dir/data" MESHY_API_KEY= NPC_LLM_KEY= \
    dotnet app/bin/Release/net10.0/UltimaServer.dll >"$test_dir/api.log" 2>&1 &
api_pid=$!
python3 -u -m http.server 0 --bind 127.0.0.1 --directory "$site" >"$test_dir/web.log" 2>&1 &
web_pid=$!
for attempt in {1..30}; do
    api=$(sed -n 's/.*Now listening on: \(http:[^ ]*\).*/\1/p' "$test_dir/api.log")
    web=$(sed -n 's/^Serving HTTP on 127.0.0.1 port \([0-9]*\).*/http:\/\/127.0.0.1:\1\//p' "$test_dir/web.log")
    if [[ -n "$api" && -n "$web" ]]; then break; fi
    sleep 1
done
test -n "$api"
test -n "$web"
if [[ -z "${ULTIMA_CHROMIUM:-}" ]]; then
    ULTIMA_CHROMIUM=$(command -v google-chrome || command -v chromium)
fi
ULTIMA_SITE="$web" ULTIMA_GARDEN_API="$api" ULTIMA_MODE=main ULTIMA_CHROMIUM="$ULTIMA_CHROMIUM" \
    ULTIMA_CHROMIUM_ARGS="${ULTIMA_CHROMIUM_ARGS:---no-sandbox --use-angle=swiftshader --enable-unsafe-swiftshader}" \
    dotnet run --project tests/WorldCollisionE2E -c Release -- "$scenario"
