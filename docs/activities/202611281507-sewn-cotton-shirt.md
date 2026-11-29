# Sewn cotton shirt for the player avatar

## Investigation

The previous shirt used separate, overlapping sleeves and a torso shell.
The result looked padded around the shoulders. The Innerscene body already
provides the complete skin and the common 53-bone skeleton.

The authoring workflow follows the Blender skills for
[clothing](https://github.com/EL4CTEO/blender-skills/blob/main/skills/blender-clothing/SKILL.md),
[character rigging](https://github.com/EL4CTEO/blender-skills/blob/main/skills/blender-character-rigging/SKILL.md),
and [simulation](https://github.com/EL4CTEO/blender-skills/blob/main/skills/blender-simulation/SKILL.md).

## Changes

- The [pattern](https://github.com/sufficit/sufficit-game-ultima/blob/397ae58a250b90aec1dddd079832d4aef591d544/assets/characters/cotton_pattern.py) has separate front,
  back and sleeve panels in the reference body's A-pose.
- The [Blender bake](https://github.com/sufficit/sufficit-game-ultima/blob/397ae58a250b90aec1dddd079832d4aef591d544/assets/characters/bake_cotton_shirt.py) uses 82
  sewing springs, collar and shoulder pins, gravity, air damping, and
  collision against the body and waistband. It welds the seams and transfers
  the closest body surface weights by barycentric interpolation. Each
  vertex has up to four normalized joint weights.
- The exported shirt has 760 vertices and 1,400 triangles. The body stays
  complete and opaque underneath it. The hem has extra compression in the
  supine pose. At runtime the existing skeleton and fabric morph targets
  drive the garment. Cloth simulation runs during asset authoring.
- The browser regression checks that the new shirt is connected and has
  closed loops at its collar, hem, and cuffs. The existing checks also
  cover layered skin, wind response, ground contact, and outfit persistence.
  See the [asset rebuild instructions](../../assets/characters/README.md#innerscene-local-player).

## Validation and delivery

- Release publish, RulesSmoke, and the 16 Node tests passed. A clean
  rebuild from the original CC0 asset reproduced the GLB byte for byte.
- Chromium rendered the same avatar in the garden before and after. The
  new shirt was inspected from the front and back, while walking, and
  while crouching. The shoulder clearance was tuned after finding skin
  intersections in the first pass.
- The full outfit and posture scenario passed locally and on Pages in
  main-thread and worker WebGL. The Khronos glTF validator reported zero
  errors. The four existing skinned-mesh hierarchy warnings and one unused
  UV information message are recorded.
- One matched Chromium software-rendering walk sample measured skin update
  p95 at 0.50 ms before and 0.40 ms after. The GLB is 5,804 bytes smaller.
  These measurements describe the test machine and scene.
- [GitHub Pages deployment](https://github.com/sufficit/sufficit-game-ultima/actions/runs/46173849330)
  published build `7e96e7f8dc48abc320842e6c74d3b6c8b3ca3f51`, which includes
  the shirt implementation commit `9c7da1e`. The public
  build ID and garment SHA-256 matched the tested release.
