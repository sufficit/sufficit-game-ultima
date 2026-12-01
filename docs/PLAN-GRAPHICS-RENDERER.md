# Game rendering with Sufficit.Graphics

Objective: draw the game scene with the Sufficit.Graphics WebGPU renderer
instead of Babylon.js, so scene state, rendering and simulation are C#, and
the same frame packet can later run natively on the desktop through
`Sufficit.Graphics.WebGpu.Native` (Dawn over Vulkan, Metal or Direct3D 12).

## Decision (2026-11-30)

The maintainer decided that the game uses Sufficit.Graphics ("use o
graphics"). This revises the 2026-11-29 scope, which treated the library as
a visualisation component and Ultima only as a test bench. Working rules
until the maintainer says otherwise:

- Babylon.js stays as the default renderer while the Graphics path is built
  behind `?renderer=graphics`. The switch of the default, and the removal of
  Babylon.js with it (the library shows a message where WebGPU is missing),
  needs scene parity and the maintainer's approval.
- Capabilities a viewer would also use (skinning, instancing, streamed
  height-field terrain, picking, shadows, weather) go into Sufficit.Graphics
  through its own repository and review. Game rules stay in Ultima.
- Another session works in the Sufficit.Graphics repository (frame builder,
  fidelity). Changes there are agreed per checkpoint and pushed with rebase.

## What already exists

- Ultima: `Sufficit.Graphics.Physics` drives balance, segment masses and limb
  pendulums; the `/graphics/` model inspector and the canopy and rain preview
  render with `Sufficit.Graphics.WebGpu`; the foliage export uses the library.
- Sufficit.Graphics: scene graph, glTF (with Draco and KTX2), skins and
  joints, instancing, shadow maps (directional and point), picking,
  occlusion, PBR materials, rain, water, wind and volumetric fog, telemetry,
  and the native Dawn executor.
- Since `acd2753` both Ultima projects are published with AOT, as the
  library's viewer is, so per-frame scene building runs compiled.

## Open questions

- Hosting: the game draws in a worker (`OffscreenCanvas`) where the C#
  engine runs; the library's executor runs beside the Blazor component on
  the main thread. Checkpoint 2 decides whether the worker hosts the
  renderer or the main thread draws.
- Tests: the Chromium scenarios run headless with software rendering. The
  `model-preview` scenario shows that the WebGPU path can run there; every
  scenario that reads Babylon.js objects needs a renderer-neutral probe.

## Checkpoints

1. Done. Spike: draw the engine's terrain with Sufficit.Graphics.
   The `/graphics-game` page (`src/Pages/GraphicsGame*.cs`) builds the 5 by 5
   chunk window with `TerrainMesh.Build` (25 meshes, 204,800 triangles,
   85 to 124 ms on an interpreted local build) and lights it from
   `WorldLighting`. Findings:
   - The engine and Babylon.js are left-handed; the library follows glTF.
     Mirroring Z converts the scene, and the index order must be kept:
     Babylon.js front faces are clockwise and the mirror makes them
     counter-clockwise. Reversing the winding culled the whole terrain.
   - `WebGpuView` frames the whole scene after loading, so a game camera
     must be applied after the first frames; the game needs a way to turn
     framing off.
   - The lighting frame's intensities are calibrated for Babylon.js and wash
     out the PBR renderer (sun ×2.3 and hemisphere ×1.6 are guesses); the
     exposure and intensity mapping needs a calibration pass against
     captures of the Babylon.js scene.
   - Headless Chromium has no WebGPU adapter by default. It needs
     `--enable-unsafe-webgpu --enable-features=Vulkan --use-vulkan=swiftshader
     --use-webgpu-adapter=swiftshader` for software rendering, or the Vulkan
     flags for the real GPU.
   - Frame interval with the real GPU (integrated AMD): 16.7 ms, vsync bound,
     as Babylon.js. With SwiftShader the Graphics page took 133 ms per frame
     (shadows, ambient occlusion and bloom on); Babylon.js reported 16.7 ms
     there but draws only on activity, so the numbers do not compare.
     The Chromium scenarios will need reduced renderer options under
     software rendering.
   - The page now drives the engine directly (`Reset`, `ConfigurePlayer`,
     `MovePlayer`): WASD moves a capsule over the terrain with the game's
     acceleration and collision, and the orbit target follows it. A first
     light pass maps the lighting frame with fixed scales (sun 2.4,
     hemisphere 0.55, environment 0.35) and a sky and ground tint; the
     picture is readable but darker than the Babylon.js garden.
   - The camera now follows the engine's rules: page drag and wheel feed
     `AdvanceCamera` (same start as the game: behind the player, pitch 1.12,
     7.5 m, zoom to 40 m) and `TraceCameraGround` limits the distance. The
     orbit angle is negated when mirroring Z. Mesh hits are not traced yet
     because the scene has no obstacles.
   - Light check: a Babylon.js capture at the same world-clock instant
     (sun at +5°) needs software WebGL, `page.clock.setFixedTime` and an
     unreachable `api` so the game keeps the browser clock; ANGLE over
     Vulkan captures a black canvas. Overall brightness is close; Babylon.js
     adds ground textures, paints and vegetation that the spike lacks, so
     colour matching continues in checkpoints 3 and 6.
   Moved to checkpoint 2: the GPU-timed comparison, together with the
   hosting measurements.
   Delivered in `1d31ab4`, `ca85cab` and `aec2b72`; the live page walks
   with the engine camera.
2. Done. Hosting. Decided by the maintainer on 2026-11-30: the game
   renders in a dedicated worker by default, with a parameter to render on
   the main thread instead (as `?render=main` does today). Sufficit.Graphics
   creates its renderer through Blazor (`IJSRuntime`, an `ElementReference`
   canvas and `DotNetObjectReference` callbacks), so the library needs a
   worker host: an executor transport without Blazor (JSImport/JSExport over
   an `OffscreenCanvas`), sizes and input supplied by the host instead of
   DOM events, and `globalThis` instead of `window`. The library work is
   planned in the Sufficit.Graphics repository
   (`docs/PLAN-WORKER-HOSTING.md`); its worker host shipped in
   Sufficit.Graphics 1.0.98. In Ultima the scene moved into the engine
   (`engine/Ultima.Terrain/Graphics/GraphicsGameScene*.cs`, compiled into
   both the worker engine and the Blazor app) and `/graphics-game` now
   starts a module worker (`js/graphics-worker.js`) that boots the engine
   runtime and calls `StartGraphics` with the transferred `OffscreenCanvas`;
   the page forwards size, keys, drag and wheel (`js/graphics-game.js`).
   `?render=main` draws the same scene on the main thread through
   `WebGpuView`. `build-terrain.sh` copies the libraries' `_content` next to
   the worker engine. On the real GPU against the published packages both
   modes became ready in about 1.4 s with no console errors, and the player
   walked in the worker. Updating the packages from 1.0.52/1.0.60 to 1.0.98
   kept `collision`, `balance`, `poses` and `model-preview` passing; the
   latter needed to wait for either the WebGPU adapter or the WebGL fallback,
   because the availability probe now settles after the model facts.
   Delivered in `6e2254b`, deployed with `3135fce`: against the live build
   the worker mode became ready in 2.1 to 3.3 s and the main-thread mode in
   2.3 s on the real GPU. The first worker load right after the deploy failed
   on a 503 and a stale integrity digest for `Ultima.wasm` while the CDN
   caught up, and passed on the next two loads.
   Measurements (2026-12-01): `?gpuTiming=1` turns on
   `WebGpuViewOptions.GpuTiming` on `/graphics-game` in both hosts, and
   `globalThis.ultimaGraphicsStats()` returns frame rate, C#, encode and GPU
   milliseconds per pass (`GraphicsGameScene.StatsJson`). The
   `graphics-timing` scenario reads it in the worker and on the main thread
   and reads the Babylon.js game (`gfx=padrao`, main thread) through
   `EngineInstrumentation` and `SceneInstrumentation`. Local AOT build, real
   GPU (AMD RDNA 2 integrated, RADV), 1280 × 720, pixel ratio 1, two runs:

   | Path | Ready | FPS | CPU per frame | GPU per frame |
   | --- | --- | --- | --- | --- |
   | Graphics, worker | 0.8 to 0.9 s | 60 | C# 0.13 to 0.17 ms, encode 0.25 to 0.37 ms | 9.5 to 9.7 ms |
   | Graphics, main | 0.6 s | 60 | C# 0.16 to 0.18 ms, encode 0.34 to 0.36 ms | 9.6 ms |
   | Babylon.js, main (WebGL 2) | 1.8 to 2.0 s | 60 | scene 1.4 to 1.6 ms | 2.2 ms |

   Graphics GPU passes: cascade shadow 0.6 to 0.9 ms, opaque 2.8 to 3.0 ms,
   bloom 0.4 to 0.7 ms and output 5.5 to 5.7 ms. Findings:
   - Hosting costs nothing measurable: worker and main draw the same frame
     in the same GPU time, and the worker keeps the page thread free, so the
     worker stays the default.
   - CPU: the Graphics frame costs about a tenth of the Babylon.js scene
     frame on the CPU, but the scenes differ (Graphics draws 55 terrain and
     player draws; Babylon.js draws the full garden with 75 active meshes).
   - GPU: Graphics spent four times the Babylon.js garden on the terrain
     alone, and the output pass took more than half of it. Without vsync
     (`--disable-gpu-vsync --disable-frame-rate-limit`) the times stayed the
     same (Graphics about 99 FPS, Babylon.js 367 FPS), so it was not a
     presentation wait, and the scene sets no `Weather`, so no volumetric
     fog. Turning the library's ambient occlusion off cut the output pass
     from 5.5 to 0.6 ms and the frame from 9.5 to 4.5 ms; bloom costs
     0.4 ms. The Babylon.js standard profile has no SSAO, so the scene now
     leaves ambient occlusion off. After that, on the AOT build: Graphics
     4.5 to 4.6 ms of GPU per frame in both hosts (192 FPS in the worker
     without vsync) against 2.2 to 2.6 ms for the Babylon.js garden
     (359 FPS). Passes: cascade shadow 0.6, opaque 2.8, bloom 0.4 to 0.5
     and output 0.6 ms.
   - The remaining gap is the opaque pass (2.8 ms). It is shading, not
     geometry: Babylon.js draws the same 5 by 5 window of 64 by 64 chunks
     (204,800 triangles) plus the garden within its 2.2 ms. The library's
     PBR lighting and shadow sampling per pixel cost more than the
     Babylon.js standard materials; options such as half precision and the
     mobile quality tiers are to be measured with the library session.
   - Library findings for the session that owns Sufficit.Graphics: the
     ambient occlusion pass has its own pass kind but its GPU time was
     reported inside the output pass, and at 1280 × 720 on an integrated
     GPU it costs about 4.9 ms.
   - The Babylon.js main-thread game chose WebGL 2 on this machine, so the
     comparison mixes WebGL and WebGPU; its worker mode is not measured
     here because the instrumentation would have to run inside the worker.
3. In progress. Terrain: chunk streaming, ground textures and paints, carves
   and tunnels, the visible-ground registry (`TerrainVisibleGround`).
   - Streaming done: the scene keeps the 5 by 5 window around the player
     (`TerrainSurface.Chunk`, as the Babylon.js game), builds the nearest
     missing chunk once per frame, drops chunks two chunks outside the
     window (removing the node lets the library release the buffers) and
     registers each chunk with `RememberChunkMesh`/`ForgetChunkMesh`, so the
     camera trace follows the rendered ground.
   - Ground palette done: each chunk gets the engine palette
     (`RasterizePalette`, 128 texels plus a 4 texel gutter) as base colour.
     The library uploads encoded images only, so `TerrainPng` encodes it;
     V is mirrored to match the Babylon.js `invertY` upload, and the path
     texture lines up with the path trench.
   - The `graphics-game` scenario walks 40 m and checks that the window
     follows (25 chunks at start, 30 after crossing an edge), in the worker
     and on the main thread; it passed locally on the real GPU (AOT build).
     With the palette the scene draws in 4.7 to 4.9 GPU ms.
   - Seen in the capture: the background shows the environment map with a
     ground disc above the horizon instead of a sky; that belongs to
     checkpoint 6.
   - Detail ground done: `js/graphics-ground-tiles.js` lets the browser
     decode the grass and dirt WebP tiles (64 texels per 4 m, as the
     Babylon.js game) in the worker or on the page, and
     `TerrainGroundComposer` composes each chunk as the Babylon.js canvas
     does: the palette scaled to 512 texels plus a 16 texel gutter with
     bilinear filtering, each tile repeated over it and blended by its
     palette mask. The window is rebuilt once the tiles arrive; until then
     the palette ground shows. `graphics-game` and `graphics-timing` passed
     on the AOT build (GPU about 5 ms).
   - The chunks come from the engine's shared surface (`BrowserExports.Build`),
     the same one the player height and collision use, so world sculpts,
     carves and tunnels set on the engine reach the Graphics ground too.
   - Live world: `LiveGame` now draws through an `IWorldView` (`JsWorldView` for the Babylon.js game,
     `GraphicsWorldView` for this scene). `/graphics-game` joins the live session; the surface edits of each map go to
     the engine journal (`GraphicsGameScene.ApplyEdits`, posted to the worker in worker mode) and the touched chunks
     rebuild from the edited surface. `graphics-game` with a loopback server checks that another player's sculpt
     reaches the scene, in the worker and on the main thread; `world-undo`, `browser-services`, `shared-environment`
     and `backpack` passed with the refactored session.
   - Not yet: the lawn and stony surface layers that `game-ground-lawn.js`
     adds in Babylon.js (owned by the grass session), world paint updates
     after start, carves and tunnels.
4. In progress. Placements and props: catalog glTF assets, instancing, lanterns
   and point lights, collectible highlights.
   - Catalog placements done: the live map's placements reach the scene
     (`GraphicsWorldView`, posted to the worker in worker mode); the engine
     fetches the signed catalog (`assets/assets.json`), refuses bytes whose
     SHA-256 differs, reads the GLB with `GltfReader` once per asset and clones
     its nodes per placement, sharing meshes and materials. Scale, height,
     tint and yaw come from `WorldPlacementTransform`, as in the Babylon.js
     game. The Babylon.js import turns glTF content half a turn when it
     converts it to its left-handed space; in this mirrored scene that is a
     half turn under the placement's yaw. `graphics-game` plants a catalog rock
     through the server and waits for it, in the worker and on the main thread.
   - Parity: every prototype is normalized as the Babylon.js game does
     (`WorldAssetCanon`, moved out of `game-core.js`: largest side = the
     asset's canonical size, base centred). The `placement-parity` scenario
     plants a log, a stump and a rock with different yaws and scales and
     compares their world boxes, measured as Babylon.js measures instances;
     all three agree within 1 mm, which confirms the half turn. It also found
     a Babylon.js bug: the rock prototype kept the glTF root quaternion, so
     planted rocks ignored their yaw; the normalized prototype now drops it.
   - Lanterns done: the scene builds them with the Babylon.js measurements
     (base, post, four-sided roof, glass box; the library has no cylinder, so
     `GraphicsShapes.Cylinder` builds one), keeps a lit and an unlit glass and
     a point light with the lamp colour and 7 m range, and switches them each
     frame with `WorldLanterns` (enabled, output, sensor distance to the
     player). `graphics-game` places a lantern through the server and waits for
     it to shine, in the worker and on the main thread. Remote players trip the sensors
     too (checkpoint 5).
   - Lantern brightness: the `lantern-parity` scenario measures, at night from
     the spawn view, the mean luminance a lit lantern adds (one renderer per
     browser: software WebGPU frames do not reach Playwright screenshots, and
     the library has no pixel readback). Babylon.js: +0.043. The Graphics
     figure cannot be compared directly, because its initial camera sits lower
     (the player capsule hides the lantern) and its night is lighter (0.152
     against 0.083 mean luminance). Babylon.js point lights on standard
     materials fade linearly to their range without the PBR 1/π, so matching
     the ground light 1.6 to 3.5 m from the post takes 6 to 17 times the
     unitless value; the scene uses 10, and the capture shows a comparable
     warm pool (+0.010 with the lantern half hidden).
   - Parity gaps found while calibrating, both closed on 2026-12-01. The
     "low camera" was the player capsule: `MeshBuilder.Capsule` has its pivot
     at the base and the scene raised it 0.85 m, so it floated and hid the
     view; bodies now stand on the ground. The light level was fitted with
     the `light-parity` scenario (mean luminance of the grass left of the
     path, one renderer per browser): the first-pass scales were 22% too
     bright by day and by night alike, so linear scales suffice (sun 1.65,
     environment 0.25; the hemisphere term has no effect while an
     environment map is set). Result: noon 0.267 against 0.263 in Babylon.js,
     night 0.095 against 0.095. With the lantern in view and the fitted
     light, a lit lantern adds 0.012, 0.024 and 0.033 to the night frame at
     factors 10, 25 and 40 against 0.043 in Babylon.js (whose light fades
     linearly and reaches trees and grass blades this scene lacks); the scene
     now uses 40, which shows a comparable pool without clipping near the
     post.
   - Correction to checkpoint 3: the light band above the horizon is distant
     snowy terrain, not an environment disc; Babylon.js hides it with fog,
     which this scene lacks until checkpoint 6. The path also lacks the
     stony surface layer, which makes it lighter than in Babylon.js.
   - Scattered scenery done for catalog assets: `WorldSceneryPlan` (moved out
     of `game-core.js`) holds each asset's count and limits, and the positions
     come from `TerrainScatter` with the seed of the prototype name. The scene
     bakes each asset into one prototype mesh, as Babylon.js merges it, and
     draws bushes, flowers, mushrooms, ferns, logs and stumps (450 copies)
     with one instanced node per asset. `placement-parity` compares the first
     copy of three assets (position, scales, yaw: equal within 5e-6) and
     `graphics-game` waits for at least 300 copies in both modes. Copies
     inside a carve are hidden (`WorldCutsScenery`) and return when the carve
     leaves the journal, which `graphics-game` checks; wind and shrub contact
     are not applied.
   - Pines and boulders done from the C# model descriptors: the page loads
     them with `ModelLoader` and sends each one through the `models` world
     kind; `GraphicsModelBuilder` merges a descriptor group into one mesh
     (engine modifiers, engine bark, foliage and rock textures as PNG) and
     the scene scatters 64 pines and 26 boulders with the `WorldSceneryPlan`
     entries that `game-core.js` now reads too. `placement-parity` compares
     the first pine and the first boulder as well, and `graphics-game` waits
     for at least 520 copies. Differences from Babylon.js: spheres are UV
     spheres instead of icospheres, there are no bump maps, grass tufts are
     not drawn (they are invisible prototypes in Babylon.js too) and the
     loose stones are not ported. The pines' shadows lower the noon
     `light-parity` reading from .267 to .253 (Babylon.js: .263).
   - Fog was checked and is not the gap it seemed: the Babylon.js EXP2 fog
     leaves 72% of the terrain visible at 80 m; the trees hide the distance.
   - Tint done: a placement's `tintRgb` draws with tinted copies of the
     asset's materials, built once per mesh and colour (`graphics-game`
     places a red bush).
   - Not yet: uploaded assets and collectible highlights.
5. In progress. Characters: skinned player and NPCs, authored poses, garments,
   faces, name labels, remote avatars and the crowd.
   - Remote players done as capsules: the live session's joins, leaves and
     snapshots reach the scene through one (kind, JSON) channel shared with
     edits and placements (`GraphicsWorldView`, `ApplyWorldAsync`, a single
     `world` worker message). The engine's `PlayerRemoteAvatars` eases each
     body toward its pose, remote players count for lantern sensors, and the
     page reports the player's own pose to the session every 200 ms (without
     it, a Graphics player stood still at the spawn for everyone else, which
     the tests found as a collision). `graphics-game` waits for the other
     player to appear, in the worker and on the main thread on one server.
   - Bodies and animation done from the C# model descriptors:
     `GraphicsCharacterRig` is the port of `character-rig.js` for a body
     without an anatomy packet (upper body, head, eyes, shoulders, elbows,
     wrists, hips, knees, ankles; articulated limbs replace the static leg
     and arm groups; ink brows, mouth and the Guardian's eyes), and
     `GraphicsCharacterModel` holds the meshes a model shares. The player
     wears the villager, remote players and the companion the wanderer (a
     capsule until the model arrives), and the Guardian stands at the guide
     point with her marker ring. The engine's frames pose them:
     `AnimateCharacter` (player gait, arm swing, torso twist, feet height;
     the Guardian's idle), `AnimateCompanion` (patrol) and
     `UpdateRemoteAvatars` (remote poses). The engine knows the three
     positions, so the player collides with both NPCs. `graphics-game` waits
     for three bodies, for the companion to move and for the player's gait
     while walking, in both modes.
   - Not yet: the anatomy packet rig (hip roll, `LegRotations`, chest and
     clavicles), foot support on steps (`SolvePlayerSupport`), posture and
     carry poses, actions, the player's body profile and skinned avatar,
     garments, labels, dialogue with the NPCs, the crowd.
6. In progress. Lighting and weather: sun and moon, sky, fog, rain, wet
   ground, from `WorldLighting`; water and wind.
   - Weather done: each frame the engine's lighting frame sets the library's
     scene weather (`GraphicsGameScene.Weather.cs`): rain level, fog density
     and colour, wind speed and direction; the library draws the rain, wets
     and dries the ground and sways materials with a wind response (pine
     crowns .6, trunks .15). The `weather` world kind switches the engine's
     weather (clear, cloudy, fog, rain, heavy-rain). Babylon.js fogs with
     exp(-(d·ρ)²) and the library with exp(-σ·d); σ = ρ matches at the
     distance where 37% remains (140 m in clear weather). `graphics-game`
     switches to heavy rain and back in both modes and checks rain, fog, wind
     and wetness. With fog, `light-parity` reads .264 at noon and .091 at
     night (Babylon.js: .263 and .095).
   - Painted water done (`GraphicsGameScene.Water.cs`): one translucent disc
     per water brush of the journal, 12 cm above the ground, with the
     engine's ripple normal map every three metres. `graphics-game` has the
     other player paint water and waits for the surface.
   - The page applies the weather the player chose in the game's settings
     (`ultima.clima`), the preference the Babylon.js game reads.
   - Sun and moon discs done (`GraphicsGameScene.Sky.cs`): glowing spheres
     75 m from the camera along the engine's sky directions, shown by the
     engine's levels; `light-parity` checks the sun shows by day only. The
     renderer fogs them and the moon has no phase yet.
   - Not yet: the sky dome, the moon's phase, the current scrolling the
     ripples, wind on catalog shrubs, and the GPU cost of the fog (not
     measured).
7. Pending. Camera and queries: camera mesh hits, picking for collection and
   building, step surfaces and camera obstacles from the Graphics scene.
8. In progress. Grass, lawn and canopy, with the session that owns them.
   - Near grass done (`GraphicsGameScene.Grass.cs`): 8 m tiles of the
     engine's blade ribbons (`BuildGrassTile`, `TerrainGrassModel`), streamed
     one per frame around the player and released behind, dropped where a
     surface edit touches them, bent by the renderer's wind. It uses the
     engine's constrained profile (compact ribbons, 15 clumps per tile edge),
     so the blades are sparse without the planted lawn. `graphics-game`
     waits for the tiles in both modes; the worker read 38 fps on the test
     GPU with the machine under load (no comparison before the grass).
   - Not yet: the distant ring, the planted lawn, the range fade, wetness,
     footprints and shrub contact, the canopy.
9. In progress. Renderer-neutral test probes; every Chromium scenario passes on
   the Graphics path in worker or main mode as decided in checkpoint 2.
   - The game page runs over the Graphics scene with `/?renderer=graphics`
     (`Index.GraphicsRenderer.cs`, `GraphicsHost`, `startHost` in
     `graphics-game.js`): the same interface, model loader and live session,
     with the scene in the page's canvas. The worker sends a tick five times
     a second (position, frame rate, who is within talking distance), so the
     HUD and the talk hints work; E and Escape reach the page's interaction
     and close callbacks; typing in a field does not walk the character; the
     page's `setFrozen` and `setWeather` reach the scene through
     `window.game.renderHost`, and every other scene call is ignored for
     now. The `graphics-host` scenario walks to the Guardian and waits for
     the page's hint.
   - Not yet: the scenarios themselves on this path, and everything the
     page asks of the scene besides freezing and weather (build mode,
     collecting, camera views, graphics options, station selection, world
     time, dialogue lines and animation sounds, the peer-to-peer avatars).
10. Pending. Default switch and Babylon.js removal, with the maintainer.
10b. Pending. Multitasking, requested by the maintainer on 2026-11-30 ("e multi task também se possível").
   Two routes, measured before choosing:
   - Several workers (available now): keep the scene and renderer in the rendering worker and move heavy, separable
     work to a small worker pool: terrain chunk meshes (`TerrainMesh.Build`), asset decoding and the KTX2 transcoding
     the library already runs in its own pool. Each worker runs its own .NET runtime or plain JS, so the cost is
     memory and start-up per worker.
   - .NET threads inside one runtime (`WasmEnableThreads`): needs `SharedArrayBuffer`, so the page must be
     cross-origin isolated (COOP and COEP headers). GitHub Pages does not send them; a service worker that adds them,
     or another host, would be needed, and every cross-origin asset (the Babylon.js CDN while it remains) must allow
     it. The browser multithreaded runtime is still experimental in .NET and AOT support must be checked.
11. Pending. Desktop: the native executor renders the game window without a
    browser.
12. Pending. Validate, publish and convert this plan into an activity.

Next action: checkpoint 9, the page's scene calls on the Graphics path one by
one (world time and camera views first), then name labels and collecting.
