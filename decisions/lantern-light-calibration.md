# Garden lantern light is set by the peak of its pool, not by the mean of the frame

## Context

Sufficit.Graphics 1.0.132 point lights fall with the square of the distance inside the glTF
range window (7 m for the garden's lanterns), light every surface in reach and are scattered by
the volumetric fog. Babylon.js point lights on `StandardMaterial` fade linearly to their range
and light only their assigned receivers (`game-placements.js`). On 2026-12-10 the Graphics scale
was fitted with `lantern-parity` so that a lit default lantern (13 lm on a 1.4 m post) added the
same mean luminance to the night frame in both renderers: 40 cd per unit of intensity.

The published garden holds other lanterns: its live map lists 200 to 2000 lm lanterns on 1 to 3 m
posts, all pure green (`lightRgb` 65280). With 40 they carried 78 to 108 cd, because the height
compensation applied by day only. By the shader's formulas that is 1.4 to 8.1 units of radiance on
the ground at the foot of the post, against the 0.76 from which the renderer's tone mapper starts
turning a colour towards white, and the fog scattered the same light over the whole night. The
maintainer's captures of 2026-12-19 and 2026-12-21 show the result: green saturated ground, white
spots at the foot of the short posts and a green haze over the garden.
[Rules](../engine/Ultima.Terrain/WorldLanterns.cs) · [Scene](../engine/Ultima.Terrain/Graphics/GraphicsGameScene.Lanterns.cs)

## Decision

- Lantern light is calibrated by the peak of its pool, the radiance on the ground at the foot of
  the post, under the tone mapper's limit. `RulesSmoke` checks it (`WorldLanternChecks`). The
  mean luminance of a frame may confirm a calibration; it never sets one.
- The scene figure is `WorldLanterns.SceneCandela`, 10 cd per unit of the engine's intensity: a
  2000 lm lantern on a 3 m post carries 27 cd, about 0.35 on ground of albedo 0.45 at its foot
  and 0.20 at 2 m.
- The candela of a light follows the square of its height ratio to the reference post (3.17 m)
  by day and by night, so every post gives the same light at its foot.
- By day the light is three tenths of the night figure (`LampDayRatio`), blended by the engine's
  daylight level: the pools stay near the low winter sun's share of the ground.
- `?lampScale=` and `?lampDayRatio=` override both figures while calibrating, in the worker and
  on the main thread.
- The lantern colour is the players' data. The renderer does not change it.

## Consequences

- `lantern-parity` no longer matches the Babylon.js mean by construction: the default lantern
  gives 2.6 cd. The scenario reports figures; it does not set the scale.
- More candela cannot make a lantern read brighter: past the tone mapper's limit the colour turns
  white, not brighter. A stronger lantern needs a wider pool or brighter glass.
- The change was computed from the shader and the scene's constants. The container that made it
  draws no WebGPU frame; the maintainer confirms the look on a real GPU.
