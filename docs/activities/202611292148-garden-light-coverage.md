# Keep the garden trail illuminated

## Investigation

The renderer activated only the two lamps nearest the player. Six placed
lamps were present in the production map, but the other lamps contributed
no point light to the visible terrain.

## Changes

Lamp positions are tied to their placements. The renderer assigns each
point light to intersecting meshes according to its range. The terrain can
receive six lamp lights per chunk, and other meshes receive up to two.
This preserves the existing lamp power mapping and makes the shader limit
local to receivers. The placement controller resolves the scene after
initialization in both browser renderers.
[Babylon light and material limits](https://doc.babylonjs.com/features/featuresDeepDive/lights/lights_introduction/#limitations)

## Validation and delivery

The Node regression failed with two lamps on the old renderer and passed
with all six on the new renderer even when the player moved. All 24 Node
tests, RulesSmoke and Release publish passed.

Chromium WebGL on Pages revision `1ae7018` observed six active lamps with
terrain receivers in worker and main-thread rendering. No garden edit was
submitted. In a short comparison with the same scene at the Guardian, the
median was approximately 17 ms in both modes before and after the change.
The sample is limited to this browser and scene.
[Pages delivery](https://github.com/sufficit/sufficit-game-ultima/actions/runs/46330619194)
