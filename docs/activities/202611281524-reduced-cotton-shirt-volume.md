# Reduced cotton shirt volume

## Investigation

The [sewn shirt](202611281507-sewn-cotton-shirt.md) left unnecessary
ease around the torso and sleeves. The tighter test pattern exposed skin
around the shoulder when the avatar walked or crouched. The
[Blender clothing skill](https://github.com/EL4CTEO/blender-skills/blob/main/skills/blender-clothing/SKILL.md)
recommends checking the skinned garment in multiple poses and adding
local ease where the skin pushes through.

## Changes

- Tightened the [sewing pattern](https://github.com/sufficit/sufficit-game-ultima/blob/397ae58a250b90aec1dddd079832d4aef591d544/assets/characters/cotton_pattern.py)
  across the chest and waist, and used narrower, slightly shorter sleeves.
- Kept the full skin underneath and used a
  [local clearance pass](https://github.com/sufficit/sufficit-game-ultima/blob/397ae58a250b90aec1dddd079832d4aef591d544/assets/characters/bake_cotton_shirt.py)
  after baking. The target is 10 mm at the torso and increases toward the
  shoulder where the sleeve bends. The collar and waistband retain the
  pattern fit.
- The exported rest mesh has 760 vertices and 1,400 triangles. Within
  2 cm of the lower-chest course at 1.19 m and within 18 cm of the body
  centerline, the front-to-back span fell from 29.4 cm to 26.2 cm.
  Total cloth surface area decreased from 0.692 to 0.658 m².
  The existing skeleton and fabric morphs still drive the shirt in game.

## Validation and delivery

- Compared the same avatar in Chromium from the front and back, while
  walking, and while crouching. The localized clearance removed the
  visible shoulder penetration from the sampled poses.
- Release publish, RulesSmoke, and 16 Node tests passed. The full outfit
  and posture scenario passed in both WebGL renderer modes, locally and
  in production. glTF validation reported zero errors and the same four
  skinned-node hierarchy warnings and unused UV message.
- [GitHub Pages](https://github.com/sufficit/sufficit-game-ultima/actions/runs/46175415847)
  published build `f4b9b1bccdbe0813ff9d297e1e2fc851df4e8870`.
  The public build ID and asset SHA-256 matched the tested release.
