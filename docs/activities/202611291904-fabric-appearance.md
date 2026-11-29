# Fabric appearance on the fitted outfits

## Investigation

The existing shirt, trousers, and lowered hood used uniform opaque material
tints. Their geometry and spring-driven motion were the approved fit
baseline. The clothing skill guided the material pass and in-game review.
[Game character clothing skill](https://github.com/sufficit/sufficit-ai-skills/blob/be5f1ac/skills/sufficit/game-character-clothing/SKILL.md)

## Changes

The [C# bake](../../tools/Ultima.Tools/GarmentBake.Fabric.cs) adds a matte finish
and a compact opaque tint that multiplies the player's selected dye. The
tone band follows open mesh edges using distance in rest-space metres.
The tint deforms with the garment and adds no texture fetch or geometry.
The existing body, garment fit, animation, and palette supply the baseline.
This material pass approximates edge shading with vertex tints.

## Validation and delivery

- Release publish, repository tools build, RulesSmoke, and all 16 JavaScript
  tests passed. Chromium passed the outfit preview and posture scenarios on
  the main thread and render worker. The posture scenario includes jumping,
  crawling, reclining, and sitting. Review captures compared the same avatar,
  camera, and office lighting, with equal fill light on both versions and
  glass hidden for the test camera.
- Original geometry, weights, and indices matched byte-for-byte. The motion
  target values were numerically identical. Each GLB rebaked byte-for-byte.
  The exports grew by 9,332 and 10,308 bytes. The validator reported zero
  errors and the same four and five pre-existing warnings.
- [GitHub Pages workflow](https://github.com/sufficit/sufficit-game-ultima/actions/runs/46315373255)
  published build `8c5cb1f5ac8db73fc81dc547370894ba2ccbe993`. Both served GLB
  files matched the repository. The production outfit preview passed on the
  main thread and render worker.
