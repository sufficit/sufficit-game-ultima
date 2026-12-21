# Scene sun and lantern light in the Graphics garden

Recorded on 2026-12-19 in America/Sao_Paulo, at `main` `6b3ae3c` plus the changes below. It belongs to
[the renderer plan](../PLAN-GRAPHICS-RENDERER.md), checkpoint 6 (lighting), and follows
[the default renderer switch](202612182019-graphics-default-renderer.md).

Revised on 2026-12-21: the sun and the cube shadows stay as recorded here; the lantern scale of 40
and the fifth by day saturated the garden's lanterns and were replaced. See
[the later activity](202612210400-lantern-light-peak-and-short-posts.md).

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

- `RulesSmoke`: 653 checks pass, none fails (13:15, 13:23 and 14:10 UTC, the last on the final tree).
- JavaScript suite (`node --test tests/*.test.mjs`): 44 of 44 (13:39 UTC), and it passes again on the
  final tree (14:10 UTC).
- On the final tree (`57cb25c`, the interior file byte for byte the one of `6b3ae3c`): the engine
  built with no error (13:54 UTC), then the client and `dotnet publish` without rebuilding (14:09 and 14:10 UTC).
  Earlier local build attempts ended without a build (the compiler ran out of memory, or the container's
  memory guard killed it); they are not results of the change. The published build is the Pages workflow's.
- Limits: the drawn scene was not seen. This container has no WebGPU adapter, so the figures above
  come from the shader's formulas and the scene's constants, not from pixels. `light-parity` and
  `lantern-parity` were not run again. The Babylon.js falloff is the linear one recorded by the
  first calibration; its bundle was not re-read. The Babylon.js comparison for the day figure
  assumes that falloff.
- The maintainer confirms the look on a real GPU.

Delivery: published to `main` on 2026-12-19 in America/Sao_Paulo, at 11:11, as commit `28c721d` on top of
`6b3ae3c`. The Pages workflow (run 50497395294) built the client, passed its four `release-check` jobs
(`guardian`, `contact-main`, `contact-worker`, `renderer-default`) and deployed at 11:27.

Check of the published build, between 11:29 and 11:30 on the same day, from this machine without a browser, against
<https://sufficit.github.io/sufficit-game-ultima/>:

- `build.json` and the `ultima-build` meta tag name `28c721d`, and the `ultima-renderer` meta tag reads `graphics`.
- Every file the page and its loader declare (4 in the page's integrity table, 65 in the loader's resource table)
  answers HTTP 200 with its declared SHA-256. The site serves the build the workflow's scenarios ran on.
- Not run: a browser scenario on the production site from this machine. In every reading during this check its
  anonymous memory was above the 1000 MB from which the scenario starts, the scenario harness is not built in this
  workspace, and this container draws no WebGPU frame (software rendering fails at the pixel readback). `sceneSun`
  was not read on the live site, and nothing of the look was seen.
