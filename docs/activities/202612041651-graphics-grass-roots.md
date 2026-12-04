# Root Graphics grass blades on the visible terrain

## Investigation

The Graphics grass path passed no visible-ground sampler to the procedural
ribbons. The roots inherited one terrain height per clump even on a slope.
The scene also assigned a wind-enabled material to the whole 8 m tile. The
Graphics plant sway therefore used the bounds of the entire tile as the plant
base, so wind could displace a blade at its root on the higher side of the tile.

## Changes

- Sample the same visible-ground contract used by the terrain camera, once
  per blade root. Rebuild affected grass tiles when the drawn chunk arrives
  or changes, including blades generated on the other side of a chunk seam.
- Use two mesh morph targets for horizontal bending. Their displacement is
  zero at each root and grows with the square of height above that root.
  Sample wind velocity once per tile from the existing weather model, with one
  mesh per tile. Clear weather and rain share the same anchoring.
- Add RulesSmoke checks for root height on a slope, stationary roots in wind,
  directional tip movement, and return to the resting shape in still air.

## Validation and delivery

- RulesSmoke, all 44 JavaScript unit tests, Release publication of the
  worker and Blazor client, and Chromium Graphics scenario checks in both
  rendering modes passed locally.
- A first-person AMD WebGPU capture at (6, 5) confirmed the grass tiles
  and storm wind on the corrected build, with no renderer errors. The
  procedural near grass retains its compact ribbon density.
- [Pages workflow 47410022060](https://github.com/sufficit/sufficit-game-ultima/actions/runs/47410022060)
  published commit `776837690168ae2b55ce2a478409912181c46f7f`. The live
  Graphics worker served the expected revision and rendered the garden in
  first person with wind and heavy rain on AMD RDNA-2 WebGPU.
