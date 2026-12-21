# Lantern light by the peak of its pool and calmer on short posts

Recorded on 2026-12-21 in America/Sao_Paulo, at `main` `4043b71` plus the changes below. It belongs to
[the renderer plan](../PLAN-GRAPHICS-RENDERER.md), checkpoint 6 (lighting), follows
[the scene sun and lantern light](202612191005-graphics-scene-sun-and-lantern-light.md) and records
[the decision](../../decisions/lantern-light-calibration.md).

## Investigation

### Request

On 2026-12-21, 01:39 UTC, the maintainer sent a capture of the published game and wrote "piorou
muito". The published build was `4043b71`, whose game code is the one of `28c721d`. The capture
shows the whole garden green: the ground saturated around every post, white patches at the foot of
the short posts in the foreground, bright specks over the near ground, and a darker green distance.
By the garden's clock (the server's UTC at Greenwich, `WorldSky`) it was night.

### What the renderer does with a lantern light

Read in the installed package, Sufficit.Graphics 1.0.132, decompiled with ILSpy 11.3 and in the WGSL
sources embedded in `Sufficit.Graphics.WebGpu.dll`:

- `FrameLights.WriteLight` sends a point light as `Color * Intensity` (candela), its position and
  its `Range` (7 m for the garden, `WorldLampReceivers.Range`).
- `incident`: radiance = candela / distance², times the glTF range window `(1 - (d / range)^4)^2`.
- `display`: exposure 1, `neutral` (Khronos PBR Neutral: linear up to 0.76, then compressed towards
  white), then sRGB.
- `volumetrics`: the fog scatters every local light in reach of each step (`lightAt`).

On ground of albedo 0.45 (`RoughnessFactor` .92, metallic 0) the radiance is albedo / π times the
irradiance. The live map (revision 122) lists thirteen lanterns: six of 2000 lm on 3 m posts, four
of 500 lm on 1.5 m posts and three of 200 lm on 1 m posts.

| Lantern | Intensity | Candela at night | Radiance at the foot, 1 m, 2 m, 3 m from the post |
| --- | --- | --- | --- |
| 2000 lm, 3 m | 2.70 | 108 | 1.41, 1.20, 0.78, 0.42 |
| 500 lm, 1.5 m | 2.24 | 90 | 4.58, 2.88, 1.17, 0.47 |
| 200 lm, 1 m | 1.94 | 78 | 8.12, 3.56, 1.02, 0.36 |

- The scale of 2026-12-10 (`LampScale` 40) was fitted so that the default lantern (13 lm on a 1.4 m
  post) added the same mean luminance to the night frame in Babylon.js and here. The mean of a frame
  hides the peak of an inverse-square light: with 40 even the default lantern put 2.4 at the foot of
  its post, and the garden's lanterns saturated every surface within 2 to 3 m of their posts. Past
  0.76 the tone mapper turns a colour towards white, which is the white at the foot of the short
  posts, where the candela did not drop with the height because the compensation applied by day only.
- By day (a fifth, with the height compensation) the pools were 0.22 to 0.31 at the foot: under the
  limit, but four to five times the ground's share of the December sun (0.06).
- With the clear weather's fog (0.0072 per metre), a view ray passing 1 m from a 108 cd post gathers
  0.17 of green radiance and 0.07 at 2 m, against a night fog colour of 0.036, 0.056 and 0.10. With
  thirteen lanterns the whole night turned green.
- The boundary between the pale near ground and the darker distance may lie where the lawn strips
  end (8 to 11 m from the player, `WorldTerrainQuality.Grass`): the strips carry an emissive colour
  the bare terrain lacks (`GraphicsGameScene.Lawn.cs`), catch the lantern light on both faces and
  are switched off at that distance without a fade. This is a hypothesis read from the code and
  the capture, not measured; the overdrive may as well have drawn the edge of overlapping lantern
  pools.

## Changes

1. `WorldLanterns.Scale` blends the night and day candela by the daylight level and multiplies both
   by the square of the height ratio to `ReferenceHeight` (3.17 m): a shorter post gives less light
   by day and by night, so every post gives the same light at its foot.
2. `WorldLanterns.SceneCandela` is 10 and `FootIrradiance` gives the irradiance at the foot of a
   post. `GraphicsGameScene.LampScale` uses it: a 2000 lm lantern on a 3 m post carries 27 cd, which
   is 0.35 at the foot, 0.20 at 2 m and 0.014 at 5 m; the 500 lm and 200 lm lanterns on their short
   posts carry 6.2 and 2.6 cd.
3. `LampDayRatio` is 0.3: by day the 2000 lm lantern's pool is 0.11 at the foot and 0.06 at 2 m,
   near the ground's share of the low winter sun and under the summer sun's.
4. `?lampScale=` and `?lampDayRatio=` override both figures on the game page (worker and main
   thread), through `graphics-game.js`, `graphics-worker.js` and `StartGraphics`.
5. `RulesSmoke` checks the height compensation at night and by day, and that the strongest lantern
   the model allows (5000 lm) stays under the tone mapper's limit at the foot of any post.

The lantern colour was not changed: it is the players' data.

## Validation and delivery

- `RulesSmoke`: 654 checks pass, none fails (06:39 UTC, and again at 07:29 UTC on the final tree;
  the project compiles the engine's rules, not the scene's files).
- The engine's 285 sources were compiled once with the C# compiler alone, without MSBuild and
  without source generators (07:28 UTC): the 11 errors are all in five files that need the JSON
  source generator or a generated partial method, none of them in this change, so the scene's edited
  files compiled.
- JavaScript suite (`node --test tests/*.test.mjs`): 44 of 44, before and after the bridge change
  and on the final tree; `node --check` passes on both edited modules.
- Not run here: a local `dotnet publish` of the client. The engine and the client did not compile in
  this container: of four attempts between 06:22 and 07:09 UTC, three ended under the memory guard
  (exit 137) and one stopped for lack of the restored assets file, with about 1.3 GB of the 2 GB
  already taken by the executor. The published build is the Pages workflow's, which runs
  `RulesSmoke`, the JavaScript suite, the build and its four release checks before deploying.
- Limits: the drawn scene was not seen. This container has no WebGPU adapter, so the figures above
  come from the shader's formulas and the scene's constants, not from pixels. `lantern-parity` and
  `light-parity` were not run. The edge of the ground cover is a hypothesis. The maintainer confirms
  the look on a real GPU.

Delivery: published to `main` on 2026-12-21 in America/Sao_Paulo, at 04:32, as commit `effe823` on top of
`4043b71`. The Pages workflow (run 50752091175) built the client, passed its checks and deployed at 04:45.

Check of the published build, about 06:00 on the same day, from this machine without a browser, against
<https://sufficit.github.io/sufficit-game-ultima/>:

- `build.json` names `effe823`, and the `ultima-renderer` meta tag reads `graphics`.
- Every file the page and its loader declare (4 in the page's integrity table, 65 in the loader's resource
  table) answers HTTP 200 with its declared SHA-256.
- Not run: a browser scenario on the production site, and the night look on a real GPU. The maintainer
  confirms the look.
