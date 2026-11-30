# Scenery detail by viewing distance

## Investigation

Grass blades previously shrank to the ground at the end of the near band.
The soil texture alone made the distance beyond that band look bare.

## Changes

- Add Normal, Dense and Very dense under Graphics. Save the density locally
  and apply it on reload. Keep the distant density and the economy budget
  independent of the selected near density.
- Blend detailed 8 m grass tiles into 24 m distant tiles. Each distant clump
  uses one triangle and a shader without wind animation or specular highlights.
  Preserve terrain masks and damp appearance. Fade distant grass into the terrain.
- Resolve detail bands from the player's species in C#. Human grass ranges are
  30 and 72 m in standard mode and 20 and 52 m in economy mode. The elf profile
  extends the bands by 40 percent for future character-catalog integration.
- Fade detailed canopy flutter while retaining the overall tree silhouette and
  bend. The geometry reduction in this delivery applies to grass.

## Validation and delivery

- Terrain WASM, Release publish, 375 C# checks and 32 JavaScript tests passed.
- Local and live Chromium exercised WebGL2 main and worker and WebGPU main.
  The same near tile had 2,800, 3,840 and 5,560 vertices across the three menu
  options. Near and far shader variants were ready, and live checks found
  visible distant tiles centred over 44 m away and enabled trees with flutter
  faded out.
- Three local WebGL2 worker runs at 1280 × 800, normal density, gave median
  trial p95 scene CPU time of 4.2 → 4.4 ms and GPU elapsed time of 5.75 → 5.99 ms.
  The measurements are specific to the test host.
- Code commit `fe57cbb` was verified on live build `99a4b0e`.
  [Pages run](https://github.com/sufficit/sufficit-game-ultima/actions/runs/46441798024).
