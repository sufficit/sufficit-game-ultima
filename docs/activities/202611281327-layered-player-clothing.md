# Layered player clothing

## Investigation

The original wardrobe assigned garment materials to subsets of the body
mesh. Covered areas had no independent body layer underneath. Raw
offsets of the decimated source were also unsuitable for apparel because
its discontinuities opened seams when displaced.

## Changes

- Retain the full 18,000-triangle skinned body. Generate separate,
  continuously connected cloth panels for the torso, sleeves, trousers, and
  boots, using a 4,096-triangle apparel budget.
- Fit the garment profile in the Innerscene bind pose with ease around
  the torso and legs. Transfer up to four normalized bone weights to
  each new vertex. Ship opaque materials and keep the player's original
  skin and wardrobe palette beneath them.
- Apply airflow-driven drape targets to the shirt hem and trouser cuffs.
  Compress the back and hips with a second target when the character
  lies down. Adjust scarf placement for the roomier shirt.
- Preserve the existing 53-bone rig, attach all layers to it, and verify
  the new GLB by SHA-256. The binary grew by about 59 KiB.
  See [rebuild instructions](../../assets/characters/README.md#innerscene-local-player).

## Validation and delivery

- The glTF validator reported zero errors. It reported that the four
  skinned mesh nodes sit beneath the imported rig root. The skin's
  texture-coordinate information is retained from the source.
- The Release publish, RulesSmoke, and JavaScript checks passed.
  Chromium verified separate opaque garment geometry, all body indices,
  fabric response to wind, and the existing crouch, crawl, jump, sit
  and lie-down scenarios in both local renderer modes.
- Checked front and rear lighting, standing drape and a crouched pose
  in Chromium. Captured the old and corrected outfit side by side.
- The equivalent main-thread walking sample measured mean skin bridge
  time of about 0.181 ms before and 0.186 ms after. The full frame median
  was 1 ms in both short samples on the test system.
- Verified commit `89e04c2` on the
  [GitHub Pages deployment](https://github.com/sufficit/sufficit-game-ultima/actions/runs/46164853023).
  The hosted GLB SHA-256 matched the repository asset. The live outfit
  scenario passed in both renderer modes after tightening the test's
  landing check to wait for ground contact before pressing crouch.
