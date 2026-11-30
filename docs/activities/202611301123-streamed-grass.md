# Streamed garden grass

## Investigation

The garden scattered 420 grass instances with a visibility and transform cost
per tuft. That representation left conspicuous gaps and did not scale well to
continuous coverage.

## Changes

- Generate deterministic blades on the same grass mask as the terrain surface.
  The 8 m tile boundaries share one world lattice. Path, snow, exposed rock
  and painted materials reduce or suppress coverage according to that mask.
- Share one material across merged grass tiles. Scale blades down near the
  range limit, disable out-of-range tiles, use Babylon frustum culling for
  enabled tiles and release distant geometry. The normal range is 30 m and
  the economy range is 20 m with lower density.
- Sample the local wind field per tile. Bend blades in the vertex shader and
  darken, lower and increase the gloss of wet grass. Preserve the previous
  collectible grass IDs through pickable proxies excluded from rendering.

## Validation and delivery

- Release publish, terrain WASM, 372 C# checks and 32 JavaScript tests passed.
- A local Chromium WebGL2 worker test used the same fixed 1280×800 scene on
  Ryzen 9 9950X3D and integrated Radeon graphics, with three steady-state
  trials per revision. The median trial mean CPU scene time fell from 5.24
  to 2.99 ms and the median trial p95 from 9.2 to 4.2 ms. This measures
  scene CPU time on this host. GPU elapsed time and player hardware vary.
- Published checks observed 18–19 active tiles out of 55–59 retained, wet
  material and wind inputs, removal and recreation after travel, and a
  working pickable grass proxy in the low-poly economy profile. Verified
  WebGL visually and shader readiness in WebGPU.
- Published revision `ba90e02` includes the implementation `84307ed`.
  [Pages run](https://github.com/sufficit/sufficit-game-ultima/actions/runs/46437660477).
