# Scene sun and lantern light in the Graphics garden

Recorded on 2026-12-19 in America/Sao_Paulo, at `main` `6b3ae3c` plus the changes below. It belongs to
[the renderer plan](../PLAN-GRAPHICS-RENDERER.md), checkpoint 6 (lighting), and follows
[the default renderer switch](202612182019-graphics-default-renderer.md).

## Investigation

### Request

On 2026-12-19, 09:35 UTC, the maintainer reported a regression "both in the environment and in the
character" and sent a capture of the published game: a saturated green light around every lantern
post and over the ground, and a dark, green-tinted avatar. The published build was `6b3ae3c`, the
first to start Sufficit.Graphics by default.

### The green is a property of the world

`GET /v1/game/map` (revision 122) lists 13 lanterns, all with `lightRgb` 65280 (`#00FF00`, pure
green). The model's default (`LanternPlacementModel.LightColor`) is amber, `0xffab4d`. The posts were
placed by three players between 2026-11-25 and 2026-12-13; the map does not record who set the
colour. None has a proximity sensor, so they shine all day. The Babylon.js scene draws the same
colour: its glass and its light both read `rgbColor(rgb)` (`game-placements.js`).

### Why the new renderer made it so much stronger

Read in the source of the installed package, Sufficit.Graphics 1.0.132 (commit `4965bbc`):

- The renderer draws its default sun (`SceneLighting.SunDirection`, `SunIntensity`) only while the
  scene has no light at all. `GlobalsWriter`: the hemispheric light is used when there is no scene
  light and no image-based lighting; the default sun when `UsesDefaultSun(directional, local)`, that
  is `directional == 0 && (local == 0 || a sky is set)`. `CascadeShadows.Prepare` follows the same
  rule for the shadow light.
- The garden used that default sun and creates a point light node for every lantern, lit or not
  (`GraphicsGameScene.Lanterns.cs`). With the live map's lanterns placed, the day lost its sun, its
  shadows and its hemisphere: the garden was lit by the neutral environment (intensity at most 0.25)
  and by the green lanterns.
- A lantern light carries 78 to 108 cd (`LampScale` 40, fitted at night against the mean luminance
  of the frame). By the shader's formulas, within 2 m of a post that is 3.5 to 6.3 times the noon
  sun (0.95 × 1.65) on the ground. The Babylon.js light is about 1.9 to 2.7 and fades to its range.
- Two of the lanterns also cast cube shadows (`SceneLighting.PointShadows` defaults to 2). The
  Babylon.js game casts shadows from the sun only.
- The calibration did not meet this case: `light-parity` runs without placements and
  `lantern-parity` runs at night.

The character follows from the same cause: a body lit only by green lanterns and a dim environment.
Its colours are the outfit the engine picked (shirt `0x8A533F`, jeans) on the avatar's PBR materials.
This was not measured separately.

## Changes

1. The sun is also a directional light of the scene (`GraphicsGameScene.Lighting.cs`, rotation from
   the new `WorldSun`), with the direction, colour and intensity of the default sun, hidden while
   its intensity is zero. The shader then receives the same record it was calibrated with, and the
   shadows follow it. An interior keeps its authored light as before: the office was not reported,
   and it cannot be seen in this container.
2. The garden's lantern lights cast no cube shadows: `PointShadows = 0` when the renderer attaches
   to the garden. An interior keeps the renderer's default.
3. By day a lantern gives a fifth of its night candela (`LampDayRatio`), blended by the engine's
   daylight level and reduced on shorter posts in proportion to the square of the light's height
   (`WorldLanterns.Scale`). Night keeps the calibration.
4. The scene statistics report the sun's intensity (`sceneSun`). `RulesSmoke` checks the sun node's
   direction on a scene node read the way the renderer reads it, and the lantern scale.

The lantern colour was not changed: it is the players' data.

## Validation and delivery

- `RulesSmoke`: 653 checks pass, none fails (13:15 and 13:23 UTC, on the final rules).
- JavaScript suite (`node --test tests/*.test.mjs`): 44 of 44.
- The engine, the client and `dotnet publish` (no trimming) built with no error on the tree before
  the interior file was restored to the published version; that file is byte for byte the one of
  `6b3ae3c`. The published build is the Pages workflow's.
- Limits: the drawn scene was not seen. This container has no WebGPU adapter, so the figures above
  come from the shader's formulas and the scene's constants, not from pixels. `light-parity` and
  `lantern-parity` were not run again. The Babylon.js falloff is the linear one recorded by the
  first calibration; its bundle was not re-read. The Babylon.js comparison for the day figure
  assumes that falloff.
- The maintainer confirms the look on a real GPU.
