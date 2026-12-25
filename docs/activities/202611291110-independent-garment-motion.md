# Independent garment motion

## Investigation

The selectable shirt and hoodie already used separate skinned meshes. The
previous movement shape followed the stride directly, which made the loose
areas settle in sync with the joints. The rest fit and opaque skin layer
were retained as the starting point for the motion changes.

## Changes

- The [C# outfit simulation](../../engine/Ultima.Simulation/PlayerOutfit.cs)
  uses damped springs for fore-aft and lateral fabric motion. Actual avatar
  velocity, turn rate, gait phase, and weather drive those springs. The
  motion decays after the player stops.
- [Garment authoring](https://github.com/sufficit/sufficit-game-ultima/blob/397ae58a250b90aec1dddd079832d4aef591d544/assets/characters/garment_motion.py) adds
  bounded blend shapes around the shirt hem and cuffs, the trouser cuffs,
  and the lowered hood. The upper torso and hood neckline preserve their
  rest fit. The renderer reduces the sway during ground-contact poses and
  blends a compression shape.
- The motions approximate soft fabric through authored deformations and
  springs. The mesh uses the avatar rig for its main pose and the
  authored shapes for secondary motion.

## Validation and delivery

- RulesSmoke checks directional response, reversal lag, and settling.
  The JavaScript unit tests and the Release publish passed locally.
- Both GLBs preserved the base geometry. Rebaking each output produced
  the same file. The maximum individual motion-target offsets were
  approximately 23 mm for the shirts, 14 mm for the trousers, and 27 mm for
  the hood. Khronos validation reported zero errors, four and five
  skinned-node hierarchy warnings, respectively, and one unused-object
  note per file.
- The `outfit-preview` and `outfit-posture` Chromium scenarios passed in
  both main-thread and worker WebGL, locally and on Pages. These checks
  cover airflow on layers, outfit selection, and grounded postures.
- The [Pages workflow](https://github.com/sufficit/sufficit-game-ultima/actions/runs/46271054847)
  deployed build `9aeaf73aca400adb9f18ae17793a382793a983ef`. Both served
  GLBs matched the checked-in bytes.
