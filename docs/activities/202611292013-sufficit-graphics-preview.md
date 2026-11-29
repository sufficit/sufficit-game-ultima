# Sufficit Graphics renderer preview

## Investigation

Ultima uses Sufficit.Graphics.Physics for character balance and pendulums.
Sufficit Graphics also provides a C# scene graph, glTF reader, and WebGPU
renderer for Blazor. A dedicated preview exercises the renderer on the
current packaged assets and keeps the main game available on WebGL.

## Changes

- Added the interactive [model preview](../../src/Pages/GraphicsPreview.razor)
  at `/graphics/`. It loads the pine, fern and stump into the Sufficit
  Graphics renderer. The C# loader checks each file against the existing
  game catalog before decoding it.
- The view reports unavailable WebGPU and links back to the game. The
  preview uses one sample per pixel and a 512 texel shadow map. The new
  core, glTF, and WebGPU assemblies total 103 KiB in the Release Brotli
  output. The browser loads the renderer's JavaScript when the preview
  component starts.
- The main game uses its existing Babylon.js renderer. Migration of the
  playable scene and comparison on physical GPUs require separate work.

## Validation and delivery

- Release publish, RulesSmoke, and all 16 JavaScript tests passed. The
  outfit preview smoke passed locally on both game render paths.
- Chromium with software WebGPU rendered all three models. A modified
  GLB failed verification, and disabling WebGPU showed the accessible
  message and a working route back to the game.
- [GitHub Pages](https://github.com/sufficit/sufficit-game-ultima/actions/runs/46321749361)
  served build `fa11b59b1a09b7e9393403cd625b8cb49e8acec6`. The rendering, checksum, and
  unavailable checks also passed against that deployment.
