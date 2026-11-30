# Game rendering with Sufficit.Graphics

Objective: draw the game scene with the Sufficit.Graphics WebGPU renderer
instead of Babylon.js, so scene state, rendering and simulation are C#, and
the same frame packet can later run natively on the desktop through
`Sufficit.Graphics.WebGpu.Native` (Dawn over Vulkan, Metal or Direct3D 12).

## Decision (2026-11-30)

The maintainer decided that the game uses Sufficit.Graphics ("use o
graphics"). This revises the 2026-11-29 scope, which treated the library as
a visualisation component and Ultima only as a test bench. Working rules
until the maintainer says otherwise:

- Babylon.js stays as the default renderer while the Graphics path is built
  behind `?renderer=graphics`. The switch of the default, and the removal of
  Babylon.js with it (the library shows a message where WebGPU is missing),
  needs scene parity and the maintainer's approval.
- Capabilities a viewer would also use (skinning, instancing, streamed
  height-field terrain, picking, shadows, weather) go into Sufficit.Graphics
  through its own repository and review. Game rules stay in Ultima.
- Another session works in the Sufficit.Graphics repository (frame builder,
  fidelity). Changes there are agreed per checkpoint and pushed with rebase.

## What already exists

- Ultima: `Sufficit.Graphics.Physics` drives balance, segment masses and limb
  pendulums; the `/graphics/` model inspector and the canopy and rain preview
  render with `Sufficit.Graphics.WebGpu`; the foliage export uses the library.
- Sufficit.Graphics: scene graph, glTF (with Draco and KTX2), skins and
  joints, instancing, shadow maps (directional and point), picking,
  occlusion, PBR materials, rain, water, wind and volumetric fog, telemetry,
  and the native Dawn executor.
- Since `acd2753` both Ultima projects are published with AOT, as the
  library's viewer is, so per-frame scene building runs compiled.

## Open questions

- Hosting: the game draws in a worker (`OffscreenCanvas`) where the C#
  engine runs; the library's executor runs beside the Blazor component on
  the main thread. Checkpoint 2 decides whether the worker hosts the
  renderer or the main thread draws.
- Tests: the Chromium scenarios run headless with software rendering. The
  `model-preview` scenario shows that the WebGPU path can run there; every
  scenario that reads Babylon.js objects needs a renderer-neutral probe.

## Checkpoints

1. Pending. Spike: draw the terrain chunks from `Build` and the player's
   position marker with Sufficit.Graphics under `?renderer=graphics` on the
   main thread, with the camera from `AdvanceCamera` and the light from
   `AdvanceLighting`. Measure frame time against Babylon.js on the same
   scene (software and real GPU).
2. Pending. Hosting decision: worker or main thread, with measurements.
3. Pending. Terrain: chunk streaming, ground textures and paints, carves and
   tunnels, the visible-ground registry (`TerrainVisibleGround`).
4. Pending. Placements and props: catalog glTF assets, instancing, lanterns
   and point lights, collectible highlights.
5. Pending. Characters: skinned player and NPCs, authored poses, garments,
   faces, name labels, remote avatars and the crowd.
6. Pending. Lighting and weather: sun and moon, sky, fog, rain, wet ground,
   from `WorldLighting`; water and wind.
7. Pending. Camera and queries: camera mesh hits, picking for collection and
   building, step surfaces and camera obstacles from the Graphics scene.
8. Pending. Grass, lawn and canopy, with the session that owns them.
9. Pending. Renderer-neutral test probes; every Chromium scenario passes on
   the Graphics path in worker or main mode as decided in checkpoint 2.
10. Pending. Default switch and Babylon.js removal, with the maintainer.
11. Pending. Desktop: the native executor renders the game window without a
    browser.
12. Pending. Validate, publish and convert this plan into an activity.

Next action: checkpoint 1.
