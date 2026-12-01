# JavaScript logic to C#

Objective: move the remaining game and simulation decisions from
JavaScript to the C# engine (`engine/Ultima.Terrain`, exported through
`BrowserExports.*.cs`). JavaScript keeps browser and renderer work: scene
graph reads and writes, meshes, materials, DOM, input events, fetch, WebRTC,
audio and workers. Continues
[Character motion in C#](activities/202611301037-character-motion-csharp.md),
which moved the character motion path.

Scope excludes the grass, lawn and canopy modules while another session
owns them, and the renderer itself (Sufficit.Graphics workstream).

Acceptance criteria per checkpoint:

- The decision or formula lives in a C# class that RulesSmoke compiles
  (`Player*.cs`, `Terrain*.cs`, `World*.cs`) and checks.
- JavaScript only gathers scene inputs, calls the export and applies the
  result.
- RulesSmoke, `node --test tests/*.test.mjs` and the Chromium scenarios that
  cover the path pass in worker and main modes, locally and against the
  live build.

## Inventory (2026-11-30)

Ranked by the amount of decision logic moved. Paths are under
`src/wwwroot/js/`.

| # | Where | Logic still in JavaScript | Size |
| --- | --- | --- | --- |
| 1 | `game-core.js` `weatherUpdate`, `applyGroundLight` | Weather blend, sun and sky light, fog, sun and moon discs, shadow switch, rain rate and direction, wet ground | ~100 |
| 2 | `game-core.js` `traceWorld`, `applyCameraView` | Camera ground march and clearance, first-person eye height from posture, close-view blend | ~70 |
| 3 | `game-core.js` `visibleGroundHeight` | Height of the rendered terrain triangles | ~45 |
| 4 | `game-core.js` `trackObstacle`, `trackGlbObstacle` | Solid and soft asset tables, trunk radius, flat-object skip, long objects split into circles | ~45 |
| 5 | `game-placements.js` lantern functions | Lantern reach, lumens curve, proximity activation, nearest lamps per mesh, placement parameter clamps | ~130 |
| 6 | `game-core.js` `syncCharacterHitboxes` | Proximity gate, contact ids, arm-pair retry decision, corrections | ~60 |
| 7 | `game-core.js` `terrainClickImpl`, `recordTunnelPoint` | Build-mode clicks, cave and tunnel radii and depths, rounding and clamps | ~55 |
| 8 | `game-core.js` `updateCharacterPose` | Facing the dialogue partner or action point, marker dispatch, action end | ~50 |
| 9 | `character-skin-preview.js` `update` | Body placement for prone, sit and crawl, pelvis travel scale, garment morph weights | ~40 |
| 10 | `game-core.js` `tick` | HUD and network sampling policy | ~30 |
| 11 | `game-core.js` `checkNear`, `updateNearbyObject`, `interact` | NPC and lantern proximity | ~30 |
| 12 | `game-core.js` `collectionTarget`, `collectAt` | Gather versus dig, collected check, reach offset | ~40 |
| 13 | `game-core.js` scatter placers, `seedHash` | Scatter budgets and defaults, FNV-1a seed shared by all clients | ~45 |
| 14 | `game.js` pose persistence | World bounds, room inset, rounding, write throttle | ~40 |
| 15 | `graphics-budget.js` `sample` | Adaptive resolution controller | ~30 |
| 16 | `game-core.js` `renderFrame`, `applySize` | Draw pacing and resolution caps | ~35 |
| 17 | `character-rig.js` `applyPosture` | Blend of the posture joint angles | ~20 |
| 18 | `world-hud.js` | Altitude and wind colour bands, radar range, sun bearing | ~35 |
| 19 | `game-core.js` remote and wanderer spawn, `MAP_CELL` | Spawn grid, world clamp, cell size duplicated from the server | ~25 |
| 20 | `ai-cpu.js`, `voice.js` | Guardian prompt, history window, reply limits, voice pitch | ~40 |

Smaller items: crowd yaw step and culling interval (`game-crowd.js`),
water scroll (`game-water.js`), message limits and offer retries
(`net.js`), dig and gather sound noise (`game.js`), grass texture seed.

## Compilation

Until 2026-11-30 the engine ran interpreted in the browser: the published
`dotnet.native.wasm` matched the stock .NET 10 runtime, so every C#
migration traded JavaScript JIT speed for the IL interpreter. Both projects
now take `-p:UltimaAot=true` (as the Sufficit.Graphics viewer does) and the
Pages workflow publishes the worker engine and the Blazor app with it.
Measured on local builds of the same revision:

| Measure | Interpreted | AOT |
| --- | --- | --- |
| `camera-performance`, 1,800 rays, worker | 7.7 ms | 4.8 ms |
| `camera-performance`, 1,800 rays, main | 10.0 ms | 3.2 ms |
| Cold load to a ready player, worker (loopback) | 3.9 s | 2.7 s |
| Cold load to a ready player, main (loopback) | 3.0 s | 2.3 s |
| Framework download, gzip (app + worker) | 6.0 MB | 15.5 MB |
| Local publish time (engine + app) | 29 s | 137 s |

The JavaScript camera trace before checkpoint 3 took 4.4 to 4.9 ms per
batch. `collision`, `poses` (worker and main), `step`, `skin-terrain`,
`clock`, `input-devices`, `tunnel`, `terrain-cache` and `model-preview`
passed on the AOT build. `remote-performance` could not run: its
instrumentation anchors no longer match `game-core.js` (an older
refactoring changed the indentation), on both builds.

Delivered in `acd2753`; the first Pages run failed because the runner
picks its preinstalled SDK 11, which needs `wasm-tools-net10` for a net10
AOT build, so `global.json` now pins SDK 10 (`1983e11`, as in
Sufficit.Graphics). Live `dotnet.native.wasm` is 26.3 MB for the app and
8.4 MB for the worker engine, against 3.0 MB interpreted. Against the live
build `collision` (worker and main), `poses` (main) and `camera-views`
passed. `model-preview` timed out once waiting 30 s for the WebGPU adapter
right after the deploy and passed on the next run. Cold load to a ready
player over the internet: 3.3 s median in worker mode and 3.1 s in main.

## Checkpoints

1. Done. Limb collision retraction. `PlayerLimbRetraction` holds the
   arm attempts, the two-arm attempts, the shortened step scales and the
   shortened sole position; `ShortenedStepAttempt` also queries the floor,
   the step surface and the leg solve. `retractArm`,
   `retractArmsTogether` and `shortenStep` only apply each attempt to the
   bones and test the meshes. The `step` scenario hooks the new acceptance
   line and still uses the exported `SolveShortenedFoot` for its fixture.
   Delivered in `a4a9022` (deployed with `9238e5f`). RulesSmoke checks the
   attempts and the sole position; `collision` and `step` passed in worker
   and main modes locally and against the live build.
2. Done. Weather and light (#1). `WorldLighting` owns the weather
   blend toward the selected profile, the ten-second sky sampling and every
   derived value: sun intensity and colour, hemisphere light, natural light,
   shadow switch, environment and sky levels, sun and moon discs, fog
   density and colour, wet ground emissive and glint, and the rain rate and
   wind-blown drop velocities. `weatherUpdate` and `applyGroundLight` apply
   the frame from `AdvanceLighting` and `GroundLight`; `setWeather` and
   `syncWorldTime` call `SetWeather` and `ResetSky`. RulesSmoke
   `WorldLightingChecks` covers noon, midnight, the rain blend and a clock
   reset. Delivered in `ed8c532`: `clock` passed in worker and main modes and
   `hud-status` passed, locally and against the live build; `collision`
   passed locally. No browser scenario switches the weather, so the rain
   blend is covered by RulesSmoke only.
3. Done. Camera trace, eye height and visible ground height (#2, #3).
   `TerrainVisibleGround` keeps the drawn mesh of every chunk: `Build`
   registers its own output, the renderer registers meshes loaded from its
   cache with `RememberChunkMesh` and calls `ForgetChunkMesh` on disposal,
   and `Reset` drops them with the surface. `VisibleGroundHeight`
   interpolates the drawn triangles (tunnel chunks report the floor or the
   height field). `PlayerCameraTrace` marches the ground and tunnel samples
   from the nearest mesh hit and owns the clearance, the sample step, the
   minimum distance, the first-person eye height and yaw and the distance
   that hides the player's body. The renderer still finds mesh hits with
   Babylon rays and keeps its per-geometry trace cache; the
   `camera-performance` anchors stay in `traceWorld`.
   Cost: the engine runs interpreted in the browser (no AOT). The
   `camera-performance` A/B measured 7.4 to 7.6 ms per 1,800 rays against
   4.4 to 4.9 ms before (14 ms before caching the last chunk lookup), about
   4 microseconds per ray; the camera traces at most twice per frame. The
   grass callback now crosses into the engine per sample; a batch export
   for the grass module is left to its owner.
   Local limitation: `camera-views` fails at the switch to the office with
   `game is not defined` on any local build, including `origin/main`
   without this change; it passes against the live build. Delivered in `6e3a755`: `camera-views` passed in worker and main modes,
   `tunnel` and `terrain-cache` passed against the live build; locally
   `tunnel`, `terrain-cache` and `camera-streaming` passed in both modes and
   `terrain-seams` and `collision` passed.
4. Done. Obstacle rules and lanterns (#4, #5). `WorldObstacleRules` owns
   the solid and soft asset tables, the planted-object label, the pine
   trunk radius, the flat and thin object limits and the row of up to seven
   circles along an elongated object; `trackObstacle` and
   `trackGlbObstacle` only measure the mesh and register the circles.
   `WorldLanterns` clamps lantern parameters to the ranges and defaults of
   the server's `LanternPlacementModel` (one source for both), maps lumens
   to light intensity, decides the proximity sensor and picks the lantern in
   reach (2 m, lowest uid on a tie). The per-mesh light binding in
   `game-placements.js` stays: it works around the Babylon.js shader light
   budget and goes away with the Graphics renderer's clustered lights.
   RulesSmoke checks both. `collision`, `office` and `step` passed on a local
   build; `collision` failed once in each mode on "é possível contornar os
   personagens" (character avoidance, not asset obstacles) and passed in the
   other run of each mode, as it did intermittently before this change.
   `garden`, the scenario that edits lanterns in the browser, needs a
   Guardian provider fixture that is not available here and did not run.
   Delivered in `c6d40d9`; its Pages build failed because the JavaScript
   lantern tests built `createWorldPlacements` without the engine, fixed in
   `3135fce` with a stub mirroring `WorldLanterns`. Against the live build
   `3135fce`, `collision` passed in worker and main modes, and `office` and
   `model-preview` passed.
5. Done. Build mode and scatter (#7, #13). `WorldBuildTool` keeps the
   terrain tool's mode and settings (radius 0.5 to 8 m, height 0.1 to 2 m,
   material, asset), the first click of a passage and the tunnel points, and
   turns each ground click into the world operation (sculpt, paint,
   passage 1.5 m deep, cave one metre wider up to 6 m and 3 m down, tunnel
   of three points with a radius up to 3 m, place), rounded half up to the
   millimetre as before. `game.build.mode` and `game.build.state` keep their
   shape; the renderer only picks the ground, draws the tunnel guide and
   sends the operation with its client id. `TerrainScatterPlan` owns the
   FNV-1a seed every client derives (checked against the former JavaScript
   values), the attempt budgets and the limits of pines, workshop items and
   generic instances; the grass texture seed stays with the grass module.
   RulesSmoke covers both. On a local build `browser-services`,
   `local-preferences`, `tunnel` (worker and main) and `terrain-cache`
   passed; `collision` passed in worker and main modes on the second run
   (the first failed its intermittent character-avoidance check);
   `world-undo` needs a disposable backend and did not run. Delivered in `bf2e49a`.
6. Done. Character facing, proximity, collection and posture blend
   (#6, #8, #9, #11, #12, #17). Done: `PlayerFacing` turns a listening
   character towards its partner (rate 7) and any character towards its
   action point once slower than 0.4 m/s (rate 13); `WorldInteraction` owns
   the 3.2 m talking distance, when the action button inspects (a lantern,
   or an object when no NPC is near) and the collection refusals (out of
   reach first, then already collected). RulesSmoke covers them; `backpack`
   (worker and main), `input-devices` and `poses` passed on a local build.
   `collision` failed its character-avoidance check once in main mode: the
   traverse after a stumbling impact sometimes ends short of 0.8 m, which
   also happened before these changes and passes on the live build.
   Also done: `PlayerPostureBlend` blends the posture frame into the
   procedural rig's upper-body, shoulder, elbow, hip and knee pitches
   (`applyPosture` only reads and writes joints), and `PlayerSkinPlacement`
   places the dressed avatar (authored pelvis travel scaled by height,
   whether the feet follow the ground, the lying, crawling and sitting body
   pose) and computes the 21 garment morph weights of shirt, trousers and
   hood. RulesSmoke covers both; `poses` (worker and main),
   `outfit-posture` (worker and main), `office-table-jump`, `skin-terrain`,
   `skin-feet` and `balance` passed on a local build.
   Hitbox orchestration (#6): the 4 m contact range moved to
   `PlayerCharacterSpace`; the rest of `syncCharacterHitboxes` reads mesh
   bounds, asks the engine for contacts, retractions and corrections and
   applies them, so it stays as renderer glue. `collision` (worker and
   main) and `step` passed on a local build.
   Checkpoints 5 and 6 were delivered in `bf2e49a`, `da0da44`, `de5b14a`
   and `47f2d7b`; Pages cancelled the intermediate deploys after newer
   pushes and `47f2d7b` went live. Against it `browser-services`,
   `local-preferences`, `tunnel` (main), `terrain-cache`, `backpack` (worker
   and main), `input-devices`, `poses` (worker and main), `outfit-posture`,
   `skin-feet`, `balance` and `collision` (main) passed. `collision` (worker)
   failed the intermittent character-avoidance check, which also failed
   before these checkpoints; it is tracked as a known flaky check.
7. Done. Sampling, pacing, persistence, HUD, spawn and dialogue policy
   (#10, #14 to #16, #18 to #20 and the smaller items).
   - #18 done: `WorldHud` holds the radar range, sun and wind bearings,
     compass points, the radar tile colours and the wind arrow bands;
     `world-hud.js` only draws (`HudReadings`, `SampleRadarTile`,
     `SampleWindRadar` arrows). RulesSmoke `WorldHudChecks`; the `clock`
     scenario now checks the drawn HUD and passed locally in worker and main.
   - #14 done: `PlayerPoseRecord` holds the world bounds, room inset, rounding
     and write interval of the stored pose; `game.js` calls `RestorablePose`,
     `QuantizePose` and `PoseWriteIntervalMs` from the main thread runtime.
     RulesSmoke `PlayerPoseRecordChecks`; `local-preferences` (worker and
     main) and `office-table-jump` passed locally.
   - #19 done: `WorldRemoteSpawn` places remote avatars before their first
     pose and keeps outdoor targets within the world half size
     (`RemoteSpawnSlot`, `SetRemoteAvatarTarget` limit). The map cell size
     moved to `app/Terrain/TerrainMapGrid.cs`, compiled by both the server
     and the engine, so `MAP_CELL` is gone (`MapCellCenter`). RulesSmoke
     `WorldRemoteSpawnChecks`; server integration and `crowd` (worker and
     main) passed locally.
   - #20 done: the CPU `ask()` path (persona, history window, reply clean-up)
     had no caller; C# already builds the Guardian prompt and history for
     `garden()`, so `ask()` was removed and `garden()` now records the reply
     time shown by the diagnostics. Voice rate, pitch and the 400 character
     limit moved to `SpeechCue` (`src/Npc`). RulesSmoke `SpeechCueChecks`;
     `declarative-windows` (worker and main) passed the speech check locally
     and then failed at the Guardian retry message, which fails the same way
     on the live build without this change.
   - #10 done: the tick interval, the radar marker range and the radar tile
     refresh (8 m grid, every 3 s) come from `WorldHud` (`HudSampling`,
     `RadarRefresh`). RulesSmoke `WorldHudChecks`; `clock` (worker and main)
     passed locally.
   - Smaller item done: the room, player name, chat length and offer retry
     limits of `net.js` come from `WorldPeerMessages`, loaded in
     `game.net.init`; remote names are now cleaned like the local one.
     `game.net.info()` reports the room once these rules load, and
     `shared-environment` waits for it. RulesSmoke `WorldPeerMessagesChecks`;
     `browser-services` (worker and main) and `shared-environment` (worker
     and main, loopback server) passed locally.
   - The other smaller items are renderer and audio synthesis rather than
     game rules: the crowd no longer has a yaw step, the water scroll only
     moves a texture by the current already computed in C#
     (`WaterCurrent`), the dig and gather sounds are generated noise, and
     the grass seed shapes the generated blades. They move with the renderer
     migration (`PLAN-GRAPHICS-RENDERER.md`) instead of being split now.
   - Live verification: Pages deployed `99a5787` (the intermediate runs were
     cancelled by newer pushes). Against it `clock`, `local-preferences` and
     `browser-services` (worker and main), `crowd` and `office-table-jump`
     (worker) passed. `shared-environment` needs a loopback server and was
     only run locally.
   - #15 and #16 done: `WorldGraphicsBudget` (economy), `WorldFluidityBudget`
     (standard, including the `[1, .85, .70]` floor from
     [standard rendering fluidity](activities/202611302124-standard-rendering-fluidity.md)) and `WorldFramePacing` decide when a frame is drawn, when the size
     is applied again and the render buffer ratio. `graphics-budget.js` and
     its node test were removed; the tests moved to RulesSmoke
     `WorldFramePacingChecks`. `graphics` now also checks the standard
     profile (status and pixel budget); it passed locally on a real GPU in
     worker and main and on SwiftShader, as did `browser-resources`
     (economy), `clock` and `collision` (worker).
8. Pending. Validate, publish and convert this plan into an activity.

Next action: checkpoint 8, verify the live build and convert this plan into
an activity.
