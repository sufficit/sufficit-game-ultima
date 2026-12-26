# Game rendering with Sufficit.Graphics

Objective: draw the game scene with the Sufficit.Graphics WebGPU renderer
instead of Babylon.js, so scene state, rendering and simulation are C#, and
the same frame packet can later run natively on the desktop through
`Sufficit.Graphics.WebGpu.Native` (Dawn over Vulkan, Metal or Direct3D 12).

## Progress as of 2026-12-04

The [published build manifest](https://sufficit.github.io/sufficit-game-ultima/build.json) reported `776837690168ae2b55ce2a478409912181c46f7f`. Its Git history includes both fixes reported during the Graphics migration.

| Browser symptom | Fix and verification |
| --- | --- |
| Workshop menhir failed JS interop Boolean deserialization, or WebGPU startup found no adapter | [4a2c78f](https://github.com/sufficit/sufficit-game-ultima/commit/4a2c78f) fixed workshop registration and startup ordering. Chromium loaded the published menhir asset in a local AOT run. The fallback scenario simulated an unavailable adapter and checked Babylon/WebGL startup. |
| WebGPU frame callback reported `Arg_IndexOutOfRangeException` after loading the shared map | [82ed96d](https://github.com/sufficit/sufficit-game-ultima/commit/82ed96d) preserved instance indices when terrain edits hid scattered objects. Local AOT playback applied 35 edits and 23 placements, hid 20 instances and continued rendering during movement. |

The manifest confirms delivery. The replay evidence above comes from local Chromium. The migration remains open for stock hardware WebGPU measurements, sustained walking at 90 Hz or above, and the remaining renderer and desktop checkpoints below.

## Decision (2026-11-30)

The maintainer decided that the game uses Sufficit.Graphics ("use o
graphics"). This revises the 2026-11-29 scope, which treated the library as
a visualisation component and Ultima only as a test bench. Working rules
until the maintainer says otherwise:

- Babylon.js stayed as the default renderer while the Graphics path was built
  behind `?renderer=graphics`. The switch of the default, and the removal of
  Babylon.js with it (the library shows a message where WebGPU is missing),
  needed scene parity and the maintainer's approval. The 2026-12-18 decision
  below switched the default; the removal is still pending.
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

1. Done. Spike: the engine's terrain drawn with Sufficit.Graphics. Evidence in
   [the spike and hosting activity](activities/202612011700-graphics-renderer-spike-and-hosting.md).
2. Done. Hosting, decided by the maintainer on 2026-11-30: the rendering worker
   by default and the main thread with `render=main`; measurements and the AO
   decision are in the same activity.
3. In progress. Terrain: chunk streaming, ground textures and paints, carves
   and tunnels, the visible-ground registry (`TerrainVisibleGround`).
   - Done so far, with evidence in [the terrain activity](activities/202612041900-graphics-renderer-terrain.md): the streamed
     chunk window, palette and detailed ground textures, surface edits and the
     light calibration against Babylon.js.
   - Ground layers done (`TerrainGroundSplat`): the GPU repeats the grass, stony
     dirt and lawn tiles over the palette by a splat per chunk, with stone grain
     on dug chunks, shifted with height on cut walls.
4. In progress. Placements and props: catalog glTF assets, instancing, lanterns
   and point lights, collectible highlights.
   - Done so far, with evidence in [the placements and props activity](activities/202612020330-graphics-renderer-placements-and-props.md):
     catalog placements (signed catalog, canonical size, parity with
     Babylon.js), garden lanterns with point lights, scattered catalog
     scenery, pines and boulders from the C# descriptors, tint.
   - Collectible highlights done (`GraphicsGameScene.Hover.cs`); uploaded assets done (`GraphicsGameScene.Workshop.cs`).
5. In progress. Characters: skinned player and NPCs, authored poses, garments,
   faces, name labels, remote avatars and the crowd.
   - Remote players done, stand-in bodies until the wanderer model: the live session's joins, leaves and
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
     stand-in body until the model arrives), and the Guardian stands at the guide
     point with her marker ring. The engine's frames pose them:
     `AnimateCharacter` (player gait, arm swing, torso twist, feet height;
     the Guardian's idle), `AnimateCompanion` (patrol) and
     `UpdateRemoteAvatars` (remote poses). The engine knows the three
     positions, so the player collides with both NPCs. `graphics-game` waits
     for three bodies, for the companion to move and for the player's gait
     while walking, in both modes.
   - Name labels done (`GraphicsGameScene.Labels.cs`, `GraphicsLabelFont`):
     a plate above each remote player with the name in the scene's own 5 by
     7 pixel font (accents dropped), turned to the camera every frame.
     `graphics-game` waits for the other player's label.
   - Anatomy rig done for the player (`GraphicsCharacterRig.Anatomy.cs`):
     joints at the engine's model-space pivots (`PlayerAnatomy`), limbs sized
     by the resolved body, a hip roll joint above each hip and the engine's
     solved hip and ankle rotations (`LegRotations`). The page sends the
     player's body profile (`profile` world kind), which the villager model
     already uses. `graphics-game` checks the player's rig has the anatomy.
   - Dressed avatar for the player, with the skinned gait, aligned feet,
     postures, authored poses and actions: see
     [the player avatar activity](activities/202612041945-graphics-player-avatar.md).
   - Garments done: variants, hood, complexion images, fabric morphs and scarf (same activity).
   - Finger curls, arm clearance and the supine rest fit done (same activity).
   - Eye colour done (`GraphicsGameScene.PlayerEyes.cs`). Carry poses done (`GraphicsGameScene.Carry.cs`). Crowd done (`?crowd=`, `GraphicsCrowd.cs`).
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
     other player paint water and waits for the surface. Map cells and running jobs done (`GraphicsGameScene.MapMarks.cs`). Bark and rock relief done (`GraphicsModelBuilder.cs`): normal maps from the engine's heights, with 256-texel model textures.
   - The page applies the weather the player chose in the game's settings
     (`ultima.clima`), the preference the Babylon.js game reads.
   - Sun and moon discs done (`GraphicsGameScene.Sky.cs`): glowing spheres
     75 m from the camera along the engine's sky directions, shown by the
     engine's levels; `light-parity` checks the sun shows by day only. The
     renderer fogs them. The moon shows its phase (`GraphicsMoon.cs`).
   - Sun as a light of the scene done (2026-12-19): the renderer draws its default sun only while the scene has no
     light, so with the lanterns placed the day had lost its sun and shadows. The sun also travels as a directional
     light node (`GraphicsGameScene.Lighting.cs`, rotation from `WorldSun`) and the garden's lanterns cast no cube
     shadows (Babylon.js casts none). See [the activity](activities/202612191005-graphics-scene-sun-and-lantern-light.md).
   - Lantern light by the peak of its pool done (2026-12-21): the candela scale fitted to the mean luminance of the
     frame had saturated the garden's lanterns; it is now `WorldLanterns.SceneCandela` (10), a shorter post gives less
     light by day and by night, and by day the light is three tenths of the night figure (`?lampScale=` and
     `?lampDayRatio=` override both). See [the decision](../decisions/lantern-light-calibration.md) and [the activity](activities/202612210400-lantern-light-peak-and-short-posts.md).
   - Sky dome done (`GraphicsSkyDome.cs`). Fog GPU cost not measured. The current scrolls the ripples of painted water, and the leaves of
     catalog plants sway with the wind (`GraphicsFoliageWind`).
7. In progress. Camera and queries: camera mesh hits, picking for collection
   and building, step surfaces and camera obstacles from the Graphics scene.
   - Camera obstacles done (`GraphicsGameScene.CameraTrace.cs`): both views stop at what blocks the player and at rock roofs.
   - Tool clicks done (`GraphicsGameScene.Build.cs`): the page's
     `game.build.mode` selects the engine's tool through
     `window.game.queryHost`; a press and release without a drag casts the
     camera's ray (`ScreenRay`, `Scene.Raycast`) at the terrain chunks, or at
     the placements for the remove tool, and the engine's `BuildClick`
     answer goes to the page as the world command. `graphics-host` raises
     the ground with a click and waits for the edit to return through the
     live session.
   - Camera views done: V and the page's button cycle the engine's views
     (`CycleCameraView`): first person from `FirstPersonView` with the body
     hidden, and the close view pulled in by the ground trace. The orbit
     camera is pointed from an eye to a target for both. `graphics-host`
     cycles the three views.
   - Soil collecting done (`GraphicsGameScene.Actions.cs`): in collect mode
     a click on reachable ground plays the engine's dig clip (the body
     turns, bends and reaches through the character frame) and the clip's
     markers go to the page through an event queue the worker drains, so the
     page collects on the hit; out of reach, the engine's refusal shows as
     the backpack message. `graphics-host` digs and waits for the marker.
   - Object collecting done: each scatter is a `GraphicsScatterSet` whose
     copies carry the resource ids of the Babylon.js game (`pine:`,
     `scenery:<prototype>:`, `catalog:glb-<asset>:` plus the index); a click
     on a copy gathers it with the engine's clip and the item name from
     `WorldResourceLabels`. The page's `setCollectedResources` reaches the
     scene: collected copies leave their instance lists and collected soil
     digs its pit (`AddDig`) and rebuilds the chunks and grass around it.
     `graphics-host` waits for the page to report the dug soil and
     `graphics-game` hides two copies by id; the click on an object itself
     has no scenario.
   - Placements are collected too (`placed:` plus the uid) and a collected
     one is not drawn while the map still lists it. The item names moved
     from `game-core.js` to the engine (`WorldResourceLabels`,
     `ResourceLabel`), which both renderers read.
   - Tunnel guide done (`GraphicsGameScene.TunnelGuide.cs`). Painted ground and collecting water done.
8. In progress. Grass, lawn and canopy, with the session that owns them.
   - Near grass done (`GraphicsGameScene.Grass.cs`): 8 m tiles of the
     engine's blade ribbons (`BuildGrassTile`, `TerrainGrassModel`), streamed
     one per frame around the player and released behind, dropped where a
     surface edit touches them. Each blade is rooted on the drawn terrain and bends above its own base. It uses the
     engine's constrained profile (compact ribbons, 15 clumps per tile edge),
     while the authored planted lawn fills the near garden. `graphics-game`
     waits for the tiles in both modes; the worker read 38 fps on the test
     GPU with the machine under load (no comparison before the grass).
   - Range fade and distant ring done (`GraphicsGameScene.FarGrass.cs`).
     Rain splashes on plants done (`GraphicsRainSplashes.cs`). Wetness comes from the library, slower than Babylon.js.
9. In progress. Renderer-neutral test probes; every Chromium scenario passes on
   the Graphics path in worker or main mode as decided in checkpoint 2.
   - The game page runs over the Graphics scene with `/?renderer=graphics`
     (`Index.GraphicsRenderer.cs`, `GraphicsHost`, `startHost` in
     `graphics-game.js`): the same interface, model loader and live session,
     with the scene in the page's canvas. The worker sends a tick five times
     a second (position, frame rate, who is within talking distance), so the
     HUD and the talk hints work; E and Escape reach the page's interaction
     and close callbacks; typing in a field does not walk the character; the
     page's calls reach the scene through `window.game.renderHost`:
     `setFrozen` (with the dialogue partner the characters turn to),
     `characterDialogueLine` (the speaker's mouth), `resetPlayer`,
     `setWeather` and `syncWorldTime` (the sky follows the page's world
     clock); every other scene call is ignored for now. The `graphics-host`
     scenario walks to the Guardian, waits for the page's hint and the
     world clock, presses E and checks the scene froze facing her.
   - The deployment chooses the default renderer in `index.html` (the
     `ultima-renderer` meta tag, `babylon` today); `?renderer=` overrides
     it. Scenarios that build their own address follow the tag, so a whole
     run can use the Graphics path.
   - Probes done (`GraphicsGameScene.Probes.cs`, `window.game.queryHost`):
     `playerState`, `cameraState`, `build.state`, `heightAt`, `coreId`,
     `models.status`, `glb.status`, `skyStatus`, `weather.status` and
     `teleportToGuardian` answer with the shapes of the Babylon.js game;
     `keyInput`, `camBias` and `terrainClick` drive the scene; `game.mode`
     reads `worker`. A question asked before the scene exists is answered
     with nothing instead of waiting forever.
   - `world-undo` passes on the Graphics path (its log names the core):
     two clients, raising the ground with a click, undo, the curved tunnel
     as a volumetric chunk and its undo. It reads a world point's screen
     position from the new `game.project` probe, which both renderers
     answer, instead of Babylon.js objects; `debugChunk` answers the chunk's
     volume flag on the Graphics scene.
   - Input done through the engine: the game page attaches its own input
     bridge (`game.attachInput`: keyboard, mouse look, touch sticks, gamepad,
     clicks) and the scene keeps the engine's input state
     (`SetPlayerInputKey`, `SetPlayerInputTouch`, `SetPlayerInputPad`,
     `SetPlayerInputButtons`, `ReadPlayerInput`), so movement, running, the
     look stick and the posture keys follow the same rules as in Babylon.js.
   - The world HUD is fed by the scene (`GraphicsGameScene.Hud.cs`): the
     tick's sample (compass, radar tile, markers, sun and wind readings) is
     assembled in C# and the page's `world-hud.js` only draws it. The input
     device in use reaches the page's hints (`body[data-input]`).
   - The saved pose is restored and kept on this path: the page's
     `restorePose` and `sendPose` (the engine's `PlayerPoseRecord` rules)
     place the player at start (`spawn` world kind) and store, share with
     peers and report every pose.
   - Tunnels are walked on this path: with tunnels in the world the player
     and the camera pass the body's own height and the tunnel flag to the
     engine (`MovePlayer`, `AnimateCharacter`, `TraceCameraGround`), so the
     gallery and the roof above it are told apart. `setWorldEdits` and
     `setPlacements` from the page reach the scene.
   - Collecting is complete enough for the backpack scenario: the pointer's
     preview (`GraphicsGameScene.Hover.cs`: a reachable object glows,
     reachable ground gets a ring), single world ops (`applyWorldOp`: place,
     remove, customize and surface edits, `GraphicsGameScene.Ops.cs`), an
     edited chunk rebuilt in place (no hole between the edit and the new
     mesh), and a new action replacing one still playing, as in Babylon.js.
   - Scenarios passing on the Graphics path (2026-12-02): `backpack`,
     `world-undo`, `tunnel`, `clock`, `hud-status`, `character-profile`,
     `mobile-layout`, `local-preferences`, `guardian-turn-acceptance` and `poses` (2026-12-26, software WebGPU).
     Their helpers use `game.probe` (`project`, `projectNode`,
     `nodeEnabled`, `collectPreview`, `armProbe`, `setPlayerPose`,
     `setCameraBeta`), `game.lightingStatus`, `game.playerState` and
     `game.cameraState`; `backpack` keeps its Babylon.js readings for the
     Babylon.js run, and all pass there too. `world-undo` failed once in
     twelve runs waiting for the server to confirm the edit. Still failing:
     `garden` and
     `dialog-log` (the Guardian's provider message, where `garden` fails on
     Babylon.js too in the local setup), `camera-views` (gamepad camera,
     pointer lock, the office), `terrain-cache` (the OPFS chunk cache of the
     Babylon.js path), `terrain-seams`, `browser-services` and
     `shared-environment` (each reads Babylon.js objects or state this
     scene does not report yet).
   - Published game, build `f940a6650b598f9e2ed7be23fc082202bb524502`:
     `backpack` passed in the Graphics worker with mouse (DPR 1) and emulated
     touch (DPR 2), using an isolated loopback API. Each run collected one
     stump and three soil layers, measured 1.44 m total depth and verified
     persistence after reload, a 0.48 m legacy excavation and concurrent
     collection across two tabs. The mouse run also checked hover previews.
   - Scene resolution is available in the Graphics panel. Its manual scale follows
     the native device pixel ratio on resize, while the view and input coordinates
     remain in CSS pixels. Automatic keeps the native ratio within the Standard pixel
     budget ([decision](../decisions/scene-pixel-budget.md)). Reset preserves
     preferences for the other renderer. The local Release AOT scenario
     `graphics-resolution` passed in both workers at 50%, after resizing and
     reloading, and after restoring the default. RulesSmoke and 36 JS tests passed.
     The local non-AOT publish compiled but Mono asserted before game startup.
   - The game page waits for the Graphics worker to start before loading models
     and the workshop catalog. A failed start reopens the same session options
     in Babylon/WebGL. Workshop GLBs use the verified bytes from the page,
     their catalog size and the engine's seeded scatter. A local Chromium AOT
     run loaded the published `gen.menir-duravel-v2-b42e9b` file (SHA-256
     `b42e9b853211d6a2c5686019b263471c462e3ae3e5c20f4a427d6fd8f9485c31`).
     The `graphics-workshop` scenario checks registration, scattering, placement
     size, invalid GLB rejection and WebGL startup when no adapter is returned.
   - Shared-map frame regression: a carve could replace a scatter's instance list
     between WebGPU scene synchronization and packet encoding. On published build
     `4af4c24`, loading the live map produced an index exception in
     `FrameBuilder.BuildPacket`. A two-instance reproduction with the pinned
     renderer traced it to `NodeInstances.Matrix` after hiding the first copy.
     Scatters now retain their slots and use per-instance visibility for drawing,
     picking and shadows. RulesSmoke checks hiding and restoring the first copy
     while preserving the second copy's id and transform. The local Release AOT
     build replayed the 35 edits and 23 placements from the shared map: 20
     scattered instances hidden, player movement and no frame errors. The
     graphics-game browser scenario passed with an isolated API.
   - The Graphics panel applies near grass density and range, projected shadows,
     ambient light intensity and SSAO through the rendering worker. The scene
     keeps its existing defaults, including zero SSAO, zero depth of field
     and zero sharpening ("Nitidez"), both in the output pass; bloom strength starts at 100%. Density changes release
     old grass tiles and stream replacements. Preferences are applied on startup.
     The worker acknowledges the scene change before the panel saves it. Reset
     restores these settings and the native resolution preference while retaining
     Babylon-only preferences. Local Release AOT Chromium `graphics-resolution`
     verified all five active scene values, their persistence after reload, and
     reset, including resolution changes and resizing.
   - Collection audio is verified end to end in the Graphics and Babylon
     workers. On a local Release AOT build from bbf5ba0, Chromium's
     `backpack` scenario observed one object-collection sound and one
     digging sound for each of the three soil layers. It counts starts on
     a running Web Audio context and distinguishes the two cue durations.
   - The Graphics worker loads the office and other authored scenes from
     the same catalog as Babylon. It builds instanced geometry, applies
     interior finishes, lights and signs, and reuses the authored movement
     bounds and colliders. The follow camera checks solid scene geometry
     and the HUD shows the interior radar. The explicit entry point is
     `/environments?id=office&renderer=graphics`. Local Release AOT Chromium
     verified the data-only preview, reception and meeting room route,
     avatar gait, glass collision, camera containment and drag, station
     routing and mission filtering, indoor HUD, desktop and mobile viewport,
     and return to the Graphics garden. The office navigation and mission
     scenario passed on Babylon WebGL with the same floor plan and dynamic
     cast disabled in the fixture. The in-game mission panel was subsequently
     removed by request. The server API remains available.
   - Graphics receives the outside cast snapshot before or after startup and
     uses the shared C# seat and exchange navigation. It draws the named,
     articulated cast, task and status labels, and inline JPEG portrait badges.
     Local Release AOT Chromium `office-cast` passed on Graphics and Babylon:
     the same reception and seated members, heading, badges, caption updates,
     and removal on the next snapshot. Graphics now loads the verified Innerscene
     GLB once and binds a separate skeleton per actor to the same standing and
     seated pose. It applies the explicit complexion and face controls, and the
     shared PNG measurement supplies jaw width and lip fullness when omitted.
     Chromium verified the skinned bodies, portrait data with explicit overrides,
     and the procedural fallback when the GLB bytes failed SHA-256 verification.
     Graphics also draws the short and bob hairstyles and head-bound acetate
     glasses with convex lenses. The browser scenario verified explicit
     eyewear, inferred style and tint, removal on profile updates, and the
     fallback with rejected GLB bytes. Graphics layers 4,096 tapered strands on
     each of up to two nearby heads using roots sampled from the verified scalp.
     The detail enters at 2.7 m and exits at 3.1 m, with the skinned haircut
     providing coverage throughout. The shaft diameter, curl, oil and dryness
     come from the profile. Individual strands move with the head joint.
     Release AOT Chromium verified the distance transition, the corrupted GLB
     fallback, and the Babylon office regression. Three alternating pairs at
     the reception on Radeon RDNA 2 (RADV Raphael, 1280 × 800) measured median
     GPU time of 22.67 ms without strands and 22.96 ms with one detailed head.
     Draws rose from 157 to 161 and median FPS changed from 40.06 to 39.83.
     The [full-density strand migration](activities/202612040247-graphics-cast-strands.md) superseded this strand budget.
     Graphics draws live exchange links with proximity captions. Release AOT Chromium verified movement, caption range,
     removal, the Graphics model fallback and Babylon main-thread compatibility. At the fixed reception camera on Radeon RDNA 2, the link added two draws
     and median GPU time changed from 40.75 to 40.85 ms in a short A/B sample.
     The `shared-environment` scenario passed on the Graphics worker with two
     independent Chromium clients and a disposable signaling API. Each client
     saw the other's rigged avatar, position and heading. Entering and leaving
     the office removed avatars belonging to the other scene while preserving
     peer identities and the room. The indoor avatar simulation recovers after
     sustained contact blocks interpolation to an already clear peer position.
     RulesSmoke covers the delayed correction and ordinary contact. The same
     browser scenario passed on Babylon WebGL in worker and main-thread modes.
10. In progress. Default switch and Babylon.js removal, with the maintainer.
   - Done on 2026-12-18, at the maintainer's request ("migre para o Sufficit.Graphics"):
     the default is Sufficit.Graphics ([decision](../decisions/default-renderer-graphics.md),
     [activity](activities/202612182019-graphics-default-renderer.md)). Babylon.js stays behind
     `?renderer=babylon`, behind `render=main` and `gpu=0`, and as the exit where WebGPU is
     missing; its scene core loads only when it starts. The Pages workflow runs the `renderer-default`
     scenario on the published artifact before each deployment.
   - Not yet: the removal of the Babylon.js scene files. It waits for the scenarios that read
     Babylon.js state to pass on Graphics (`terrain-cache`, `terrain-seams`, `browser-services`,
     `shared-environment`, `camera-views`) and for the maintainer's decision.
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

Next action: measure stock hardware WebGPU on a compatible machine and verify a sustained Standard walking replay at 90 Hz or above. The [Chromium swap trace](activities/202612041631-chromium-swap-backpressure.md) localized the extreme XWayland startup slowdown to delayed swap acknowledgements and verified a stable local 60 Hz control with `--disable-vulkan-surface`. The [display cadence checkpoint](activities/202612041547-graphics-display-cadence.md) observed up to 99.69 presented FPS at 99.96 Hz and confirmed that the extreme drop reaches both callback clocks before presentation. The [Graphics 1.0.132 adoption](activities/202612041410-graphics-132.md) lowered the opaque GPU time and measured about 56 presented FPS in the Standard replay. The [library integration](https://github.com/sufficit/sufficit-graphics/blob/39d35fa/docs/activities/202612041328-core-map-specialization.md) verified live material edits, layered terrain and native capture compatibility. Both Ultima entry projects restored the published version in an isolated worktree, and the game worker passed a local AOT smoke test with the integration. The [inactive texture profile](activities/202612041301-inactive-texture-profile.md) measured lower GPU cost and improved walk presentation while matching HDR and depth in all paired frames. The [opaque pass profile](activities/202612041241-opaque-pass-profile.md) isolated the terrain cost and found no GPU span improvement from changing draw order or switching surface shadow filters. The [directional fog filter comparison](activities/202612041218-fog-tap-budget.md) measured GPU savings with a six-step cadence and found a thin-shadow regression in clear weather and fog. The [sustained queue comparison](activities/202612041208-fog-play-queue.md) found a backend-dependent trade-off, so the two-submission cap stays experimental. The [headed trace](activities/202612041156-fog-headed-trace.md) identified canvas frames skipped before presentation and measured the improvement with a bounded queue. The [sustained fog replay](activities/202612040453-fog-sustained-pacing.md) showed irregular submission intervals with the GPU pass span below budget. [Thin shadow validation](activities/202612040445-fog-thin-shadow-validation.md). The [daytime output experiment](activities/202612040430-daytime-output-pass.md) isolated directional shadow filtering and the 32-step candidate still exceeded 16.67 ms. [Keyboard, touch and gamepad parity](activities/202612040422-graphics-input-parity.md) passed on both renderers. [Camera parity](activities/202612040410-graphics-camera-parity.md) passed on both renderers.
See the [consolidated parity and frame-pacing results](activities/202612040310-graphics-renderer-parity.md).
