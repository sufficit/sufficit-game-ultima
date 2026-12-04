# Bring the authored Babylon lawn to Graphics

## Investigation

Matched first-person camera captures at (6, 5) showed dense foliage and
textured ground in Babylon.js, and separated procedural grass ribbons in
Graphics. The roots from the [previous fix](202612041651-graphics-grass-roots.md)
were anchored. Graphics was missing the near lawn layer and the surface
texture shared by the foliage between those ribbons.

## Changes

- Graphics loads the same verified `flora.lawn-strip` catalog asset and
  uses its leaf atlas, alpha cutoff, authored UVs and `TerrainLawn` roots.
  The four-metre tiles stream near the player under the compact lawn budget.
- The ground composer applies the lawn texture to the existing grass coverage
  mask and repeats it in 1.4 m world coordinates, including chunk gutters.
- Wind bends both layers above their individual anchors. Two joint weights
  per vertex replace morph targets for streamed grass and lawn, so each
  removed tile does not leave another set of deltas in the renderer's
  append-only morph buffer.

## Validation and delivery

- RulesSmoke, all 44 JavaScript tests, and Release publication of the worker
  and client passed. Chromium exercised the authored lawn in both Graphics
  modes, with valid growth and weather checks after terrain streaming.
- In the paired captures both cameras were at (6, 1.79, 5), facing north with
  the same downward angle. The Graphics capture shows the same authored grass
  shapes rather than isolated procedural ribbons. The near-lawn radius and
  the baked Graphics ground texture still give lighter coverage and a smoother
  surface than the Babylon material at this camera distance.
- The combined garment-and-lawn release passed the Graphics scenario locally in
  worker and main-thread modes. Lawn presence is checked in the starting
  garden, before the walking scenario leaves the planted area. A separate AMD
  WebGPU capture at (6, 5) exercised 11 lawn tiles in heavy rain with a
  6 m/s wind input.
- [Pages run 47423425822](https://github.com/sufficit/sufficit-game-ultima/actions/runs/47423425822)
  deployed `4cbd9f97195bb39f8de745a81317647067060d6a`, which contains the
  lawn commit `36ce96595878af932e405b0cc9f996810d303544`. The original
  queued run was superseded before it started. The live Graphics worker
  rendered 12 lawn tiles in the same garden view with no browser errors.
