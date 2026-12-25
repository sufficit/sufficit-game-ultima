# Garment reactions to movement and weather

## Investigation

The fitted garments shared two horizontal spring offsets. The renderer
had no vertical motion input or touchdown impulse. The existing meshes and
material pass supplied the fit baseline.
[Game character clothing skill](https://github.com/sufficit/sufficit-ai-skills/blob/be5f1ac/skills/sufficit/game-character-clothing/SKILL.md)

## Changes

- The [C# outfit controller](../../engine/Ultima.Simulation/PlayerOutfit.cs)
  gives the shirt, trousers, and hood separate damped springs. Relative
  travel, turning, stride and the weather profile drive horizontal motion.
  Wind adds flutter at rest. Vertical speed and contact drive the jump
  response, and a posture reset clears the springs.
- The [GLB bake](../../tools/Ultima.Tools/GarmentBake.cs) increases the
  trailing movement at the free edges and adds distinct lift and drop
  targets. The vertical lift targets peak at 37 to 52 mm before blending.
  The bind fit and existing compression shape remain the baseline. The
  reduced simulation uses authored shapes and the player's contact signals.
- The browser keeps active draw pacing during a jump and briefly after
  landing. Both browser render paths use the same C# packet.

## Validation and delivery

- RulesSmoke, all 16 JavaScript tests, the Release publish and both
  Chromium outfit scenarios passed locally on the main thread and worker.
  The tests exercise garment response during takeoff and descent, the
  landing impulse, crosswind, and return to rest.
- Both character GLBs rebaked byte-for-byte. Mesh attributes, indices, skin,
  materials, and ground compression matched the original assets. The
  validator reported zero errors and the same four and five existing
  warnings. The new morphs add 57,056 and 63,048 bytes to the respective GLBs.
- [GitHub Pages workflow](https://github.com/sufficit/sufficit-game-ultima/actions/runs/46316971214)
  deployed build `9a88789e78032ea1b921363bbf4df0be4babf3cf`. Both live asset
  files matched the repository. The outfit posture test passed on both
  production render paths.
