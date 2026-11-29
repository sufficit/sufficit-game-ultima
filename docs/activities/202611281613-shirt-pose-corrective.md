# Correct the shirt in the lowered-arm pose

## Investigation

The [Toigo shirt](202611281603-toigo-shirt.md) developed a sharp crease
at the underarm when the game lowered the arm from the bind pose.
The [DCC MCP Blender rigging skill](https://github.com/dcc-mcp/dcc-mcp-blender/blob/main/src/dcc_mcp_blender/skills/blender-rigging/SKILL.md)
guided the pose evaluation, and Blender's
[corrective shape reference](https://github.com/blender/blender-addons/blob/main/animation_add_corrective_shape_key.py)
describes mapping edits from the posed shape back through the armature.

## Changes

- The [offline corrective](https://github.com/sufficit/sufficit-game-ultima/blob/397ae58a250b90aec1dddd079832d4aef591d544/assets/characters/shirt_pose_corrective.py)
  uses the upper-arm pivot and nominal 0.575 rad arm drop from the preview
  rig. It relaxes the interior underarm mesh, enforces a local clearance
  target against the posed skin, and brings the displacement back to the
  bind pose through the inverse blended skin matrix.
- The correction is baked into the shirt positions. It changes 394
  vertices by up to 22.8 mm in bind space and anchors all open borders.
  The shipped mesh retains its weights, topology and fabric morph count.

## Validation and delivery

- Compared the corrected garment before and after in Chromium at rest from
  the front and rear, and inspected walking and crouching. The sharp front
  folds are reduced. A smaller crease is still visible toward the rear.
- In the isolated lowered-arm pose, 736 shared triangle edges across the
  two armholes went from 136.5° to 107.4° at the 95th percentile of adjacent
  normal angles. This is an authoring measurement for a single pose.
- Release publish, RulesSmoke and the 16 JavaScript tests passed. The
  corrected GLB rebuilt byte for byte. glTF validation found zero errors
  and the same four skinned hierarchy warnings and one UV note.
- The outfit and posture scenario passed in both renderer modes locally
  and publicly. The live build ID and garment checksum were verified.
  [Pages deployment](https://github.com/sufficit/sufficit-game-ultima/actions/runs/46179710922)
  published implementation commit `ac45f8f762e64fed5b5eb7bb520445f83a23b2bf`.
