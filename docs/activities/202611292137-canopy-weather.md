# Leaf motion and rain contact in the model preview

## Investigation

The WebGL preview tilted the whole plant with wind. WebGPU bent the plant
and added small shader flutter. Rain drew streaks around the plant, with
gradual wetness only in WebGPU. The pine and fern contain separate
textured leaf cards that can flex independently.

## Changes

- Derive two per-vertex flex shapes from the connected leaf surfaces in
  each verified asset. Weld duplicated positions at texture seams, hold the
  inner edge of each card still, and vary the phase by card. WebGPU applies
  the shapes as morph targets. WebGL updates only the matching leaf mesh.
- Sample first canopy contacts with downward rays. Rain adds short local
  deflections and splashes, and the WebGL contact streaks stop at these
  points. The preview darkens and smooths the materials over a few seconds
  of rain, then dries them after the rain stops.
- The contacts sample the base triangles, with an approximate correction
  for wind. This is a visual model of rain contact. Water storage and
  runoff along branches are outside this preview simulation.

## Validation and delivery

- Release publish, RulesSmoke, and all 23 JavaScript tests passed.
- A geometry smoke test on the packaged GLBs verified two independent leaf
  shapes with fixed vertices, separate rain and wind response, and dry
  recovery. It found 33 canopy contacts on the pine and 25 on the fern.
- Chromium with SwiftShader verified both render paths. The WebGL probe
  measured leaf vertices changing independently under wind and under rain
  alone, measured wet material darkening, and checked the splash mesh.

- GitHub Pages build `fafa51276230da174f595337527c5f3f160335ec` passed the wind, rain-only, and mixed-effects browser checks in both renderers. [Deployment workflow](https://github.com/sufficit/sufficit-game-ultima/actions/runs/46329590742).
