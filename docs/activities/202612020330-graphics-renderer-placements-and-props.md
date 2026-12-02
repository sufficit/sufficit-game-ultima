# Game rendering with Sufficit.Graphics: placements, lanterns and scattered scenery

Delivered slices of checkpoint 4 of [the renderer plan](../PLAN-GRAPHICS-RENDERER.md), recorded between 2026-11-30 and
2026-12-01 and moved here on 2026-12-02 with their measurements and limitations as written when each slice landed. The
checkpoint stays open in the plan for what is listed there as not yet done.

- Catalog placements done: the live map's placements reach the scene
  (`GraphicsWorldView`, posted to the worker in worker mode); the engine
  fetches the signed catalog (`assets/assets.json`), refuses bytes whose
  SHA-256 differs, reads the GLB with `GltfReader` once per asset and clones
  its nodes per placement, sharing meshes and materials. Scale, height,
  tint and yaw come from `WorldPlacementTransform`, as in the Babylon.js
  game. The Babylon.js import turns glTF content half a turn when it
  converts it to its left-handed space; in this mirrored scene that is a
  half turn under the placement's yaw. `graphics-game` plants a catalog rock
  through the server and waits for it, in the worker and on the main thread.
- Parity: every prototype is normalized as the Babylon.js game does
  (`WorldAssetCanon`, moved out of `game-core.js`: largest side = the
  asset's canonical size, base centred). The `placement-parity` scenario
  plants a log, a stump and a rock with different yaws and scales and
  compares their world boxes, measured as Babylon.js measures instances;
  all three agree within 1 mm, which confirms the half turn. It also found
  a Babylon.js bug: the rock prototype kept the glTF root quaternion, so
  planted rocks ignored their yaw; the normalized prototype now drops it.
- Lanterns done: the scene builds them with the Babylon.js measurements
  (base, post, four-sided roof, glass box; the library has no cylinder, so
  `GraphicsShapes.Cylinder` builds one), keeps a lit and an unlit glass and
  a point light with the lamp colour and 7 m range, and switches them each
  frame with `WorldLanterns` (enabled, output, sensor distance to the
  player). `graphics-game` places a lantern through the server and waits for
  it to shine, in the worker and on the main thread. Remote players trip the sensors
  too (checkpoint 5).
- Lantern brightness: the `lantern-parity` scenario measures, at night from
  the spawn view, the mean luminance a lit lantern adds (one renderer per
  browser: software WebGPU frames do not reach Playwright screenshots, and
  the library has no pixel readback). Babylon.js: +0.043. The Graphics
  figure cannot be compared directly, because its initial camera sits lower
  (the player capsule hides the lantern) and its night is lighter (0.152
  against 0.083 mean luminance). Babylon.js point lights on standard
  materials fade linearly to their range without the PBR 1/π, so matching
  the ground light 1.6 to 3.5 m from the post takes 6 to 17 times the
  unitless value; the scene uses 10, and the capture shows a comparable
  warm pool (+0.010 with the lantern half hidden).
- Parity gaps found while calibrating, both closed on 2026-12-01. The
  "low camera" was the player capsule: `MeshBuilder.Capsule` has its pivot
  at the base and the scene raised it 0.85 m, so it floated and hid the
  view; bodies now stand on the ground. The light level was fitted with
  the `light-parity` scenario (mean luminance of the grass left of the
  path, one renderer per browser): the first-pass scales were 22% too
  bright by day and by night alike, so linear scales suffice (sun 1.65,
  environment 0.25; the hemisphere term has no effect while an
  environment map is set). Result: noon 0.267 against 0.263 in Babylon.js,
  night 0.095 against 0.095. With the lantern in view and the fitted
  light, a lit lantern adds 0.012, 0.024 and 0.033 to the night frame at
  factors 10, 25 and 40 against 0.043 in Babylon.js (whose light fades
  linearly and reaches trees and grass blades this scene lacks); the scene
  now uses 40, which shows a comparable pool without clipping near the
  post.
- Correction to checkpoint 3: the light band above the horizon is distant
  snowy terrain, not an environment disc; Babylon.js hides it with fog,
  which this scene lacks until checkpoint 6. The path also lacks the
  stony surface layer, which makes it lighter than in Babylon.js.
- Scattered scenery done for catalog assets: `WorldSceneryPlan` (moved out
  of `game-core.js`) holds each asset's count and limits, and the positions
  come from `TerrainScatter` with the seed of the prototype name. The scene
  bakes each asset into one prototype mesh, as Babylon.js merges it, and
  draws bushes, flowers, mushrooms, ferns, logs and stumps (450 copies)
  with one instanced node per asset. `placement-parity` compares the first
  copy of three assets (position, scales, yaw: equal within 5e-6) and
  `graphics-game` waits for at least 300 copies in both modes. Copies
  inside a carve are hidden (`WorldCutsScenery`) and return when the carve
  leaves the journal, which `graphics-game` checks; wind and shrub contact
  are not applied.
- Pines and boulders done from the C# model descriptors: the page loads
  them with `ModelLoader` and sends each one through the `models` world
  kind; `GraphicsModelBuilder` merges a descriptor group into one mesh
  (engine modifiers, engine bark, foliage and rock textures as PNG) and
  the scene scatters 64 pines and 26 boulders with the `WorldSceneryPlan`
  entries that `game-core.js` now reads too. `placement-parity` compares
  the first pine and the first boulder as well, and `graphics-game` waits
  for at least 520 copies. Differences from Babylon.js: spheres are UV
  spheres instead of icospheres, there are no bump maps, grass tufts are
  not drawn (they are invisible prototypes in Babylon.js too) and the
  loose stones are not ported. The pines' shadows lower the noon
  `light-parity` reading from .267 to .253 (Babylon.js: .263).
- Fog was checked and is not the gap it seemed: the Babylon.js EXP2 fog
  leaves 72% of the terrain visible at 80 m; the trees hide the distance.
- Tint done: a placement's `tintRgb` draws with tinted copies of the
  asset's materials, built once per mesh and colour (`graphics-game`
  places a red bush).
