#!/usr/bin/env bash
# Módulo .NET WebAssembly carregado pelo worker de renderização.
set -euo pipefail
root="$(cd "$(dirname "$0")/.." && pwd)"
destination="${1:-$root/src/wwwroot/terrain-wasm}"
# Extra arguments go to dotnet publish, for example -p:UltimaAot=true.
shift $(( $# > 0 ? 1 : 0 ))
publish="$(mktemp -d)"
trap 'rm -rf -- "$publish"' EXIT
dotnet publish "$root/engine/Ultima.Terrain" -c Release -o "$publish" --nologo "$@"
mkdir -p "$destination/_framework"
cp -R "$publish/wwwroot/_framework/." "$destination/_framework/"
# Static assets of referenced libraries (the Sufficit.Graphics worker host and executor).
if [ -d "$publish/wwwroot/_content" ]; then mkdir -p "$destination/_content" && cp -R "$publish/wwwroot/_content/." "$destination/_content/"; fi
cp "$root/engine/Ultima.Terrain/host.js" "$destination/host.js"
