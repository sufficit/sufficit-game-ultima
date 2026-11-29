# Body-fitted lightweight shirt

## Investigation

The separate [Toigo garment](202611281603-toigo-shirt.md) still widened
the chest and shoulders after the [sleeve silhouette trial](202611281623-sleeve-silhouette-trial.md).
The [MetaHuman clothing skill](https://github.com/JPCrounse/blender-mcp/blob/master/skills/metahuman-clothing/SKILL.md)
describes a body-conforming fit and a shared skin-weight source for
fitted clothing. Ultima uses the Innerscene source mesh to apply that
method directly.

A trial using the already simplified gameplay body inherited open edges
in the clothing cut. The full-resolution source had coincident UV
seams that could be welded into a connected mesh before simplification.

## Changes

- [Shirt authoring](https://github.com/sufficit/sufficit-game-ultima/blob/397ae58a250b90aec1dddd079832d4aef591d544/assets/characters/fit_body_shirt.py) cuts four
  openings from the full-resolution body, interpolates the original
  skin weights, welds coincident points, and decimates after the weld.
- The base clearance is 5 mm over the upper body. It increases near the
  hem and is fitted over the existing trousers. The separate shirt
  preserves the complete opaque body and its original 53-bone binding.
- The [garment packer](https://github.com/sufficit/sufficit-game-ultima/blob/397ae58a250b90aec1dddd079832d4aef591d544/assets/characters/garment_geometry.py)
  limits the close-fit garment's existing morph displacements. The
  remaining waistband clearance allows a small amount of fabric motion.

## Validation and delivery

- Reviewed matched Chromium renders from the front, back and side in
  idle, walking and crouching. The chest depth at the measured bind
  section decreased from 24.8 cm to 23.3 cm. A small overlap remains
  near the rear hem in the still frame.
- The shirt has 1,441 vertices and 2,700 triangles. The underlying
  body positions and joint weights matched the previous GLB exactly.
- The GLB rebuilt byte for byte and the Khronos validator reported
  zero errors, four existing hierarchy warnings and one unused UV note.
- Release publish, RulesSmoke and 16 JavaScript tests passed. The
  outfit and posture scenario passed in main-thread and worker WebGL
  locally and on Pages, and the public asset checksum matched.
  [Pages deployment](https://github.com/sufficit/sufficit-game-ultima/actions/runs/46222208208)
  published implementation commit `f8a86ecd82b357a59afa8ffae0034b1aa3dba791`.
