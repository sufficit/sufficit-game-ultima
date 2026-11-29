# Long-sleeve outfit previews

## Investigation

Sketchfab's official download endpoint returned HTTP 401 for the Vroid
Hoodie Mannequin and Woman Sexy Pose V13. The Rogue model had downloads
disabled. Ultima's approved [body-fitted shirt](202611290054-body-fitted-shirt.md)
provided the base for two original variants. The hood uses generic
garment geometry and includes neither downloaded mesh data nor graphics.

## Changes

- The offline authoring step cuts the sleeves perpendicular to the source
  forearm axes above the wrists. The variant GLB holds the same body and
  rig, a 2,700-triangle long-sleeve shirt and an original 512-triangle
  [lowered hood](https://github.com/sufficit/sufficit-game-ultima/blob/397ae58a250b90aec1dddd079832d4aef591d544/assets/characters/outfit_hood.py).
- `?outfit=long-sleeve` hides the hood and `?outfit=hoodie` shows it. The
  preview shares the player's outfit palette. The hood follows the chest
  and remains lowered. The hoodie omits the scarf at the neckline.
- The ordinary URL selects the fitted short-sleeve shirt. The verified
  loader fetches the additional GLB only for the two preview variants.
  [Authoring and test instructions](../../assets/characters/README.md#try-the-long-sleeve-outfits)

## Validation and delivery

- Reviewed the front, back, walking and crouching in Chromium. The hood
  is most visible from the rear and uses the same fabric color.
- The standard shirt rebuild is byte-identical to the checked-in file.
  Khronos validation found zero errors, five skinned-node hierarchy
  warnings and one UV note in the preview GLB.
- Release publish, RulesSmoke and all 16 JavaScript tests passed.
  The [preview scenario](../../tests/WorldCollisionE2E/PlayerOutfitPreview.cs)
  checks both variants and the default query fallback in main-thread
  and worker Chromium. It passed locally and on GitHub Pages.
- [Pages deployment](https://github.com/sufficit/sufficit-game-ultima/actions/runs/46223306359)
  published commit `bb9f45e9629bcb3d98c7d67b019662d5e6b1454f`. The
  served GLB checksum matched the repository.
