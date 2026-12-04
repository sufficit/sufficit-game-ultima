# Ultima session handoff

## Investigation

This is the starting point for resuming Ultima in a new session. The source
baseline is `9a9365c` on `main`, checked on 2026-12-04 in America/Sao_Paulo.
Recheck `main` and the published build at the start of the new session.

Read [repository instructions](../../AGENTS.md), the [documentation index](../README.md),
and [the Graphics plan](../PLAN-GRAPHICS-RENDERER.md), starting at checkpoint 9.
The [earlier handoff](202612021900-handoff-avatar-carry-wheel-cast.md) gives the
movement, carrying and touch history. The status below supersedes its old cast,
renderer and browser-test status. The individual activity records retain the
implementation details and validation history.

### Resume here

1. In the Graphics plan, address camera and input parity. Reproduce `camera-views`
   and `input-devices` on an isolated Release AOT site. The camera test reads
   Babylon scene objects directly. The input test waits for `skinPreview`.
   Use renderer-neutral observations and keep the original behavioral assertions.
   Check garden and office camera controls, gamepad input and pointer lock.
2. Isolate the Graphics daylight output pass. Reuse the garden replay at fixed
   1280 × 720, DPR 1, with normal display synchronization and a physical GPU.
   Reproduce the clear camera turn and the walk in heavy rain. Log the actual
   render size, the GPU passes, average FPS and p95 draw interval. Compare the
   same clock and workload before and after a change. The targets are sustained
   60 FPS with p95 at most 16.67 ms, and preferably 90 FPS on suitable hardware.
3. Keep checkpoint 9 open for the remaining parity gaps. Terrain seams and
   cache tests also need a Graphics-compatible observation path. Shared browser
   service and dialogue failures need separate follow-up. Confirm the renderer
   switch with the maintainer once scene parity and performance are verified.

Use the [parity and frame-pacing report](202612040310-graphics-renderer-parity.md)
for the exact cases, build revisions and baseline. Keep the older
[Babylon log-pivot replay](202612031205-garden-draw-interval-budget.md) as a separate
workload when comparing the two results.

## Changes

### What the game has now

| Area | Current behavior and source of detail |
| --- | --- |
| Lawn, shrubs and weather | Short, dense lawn streams in cells with gradual distance detail. Near vegetation follows directional wind and responds to contact. Foot pressure relaxes more slowly when wet. Shrub foliage uses textured leaves and bends locally when a character passes. [Streamed grass](202611301123-streamed-grass.md), [short lawn](202611301246-short-lawn-grass.md), [leaf texture and contact](202611301501-shrub-contact-leaf-shape.md), [camera priority](202611302030-vegetation-visibility.md). |
| Dirt path | Soil material, small stones, configurable wind-driven dust and subtle footprints. Wet soil keeps impressions longer. Dust intensity, spread and randomness have tuning parameters. [Dirt path](202611301530-dirt-path-effects.md), [mud tracks](202611301618-mud-tracks.md), [track relief](202611301705-dirt-track-relief.md), [dust controls](202611301722-dust-parameters.md). |
| Excavation | Garden cuts reveal topsoil, clay, rock, pebbles, iron and copper. The current water table is at world Y = −3.5 m. Seeded weighted materials and variable thickness ranges are specified for automatic world generation. The documented weights and ranges are a design requirement. [Excavation record](202612022347-garden-excavation.md), [generation contract](../USAGE-ENVIRONMENTS.md#automatic-world-generation-terrain-layers). |
| Player movement | Horizontal momentum persists during short jumps and falls. Jump-button input, vitality, approach speed and ground slope affect the launch. Walk, run and landing changes include foot roll, support on edges and gradual transfers of weight. [Airborne momentum](202611301743-airborne-momentum.md), [jump power](202611301805-jump-power.md), [moving jumps](202611301841-jump-approach.md), [table-edge balance](202612021924-table-edge-balance.md). |
| Player poses | Forward crawl entry and backward supine descent have staged support and interruption. Standing up from supine uses the authored clip. The floor-descent check covered level-ground resting contact. [Floor descent](202612030034-floor-descent.md), [pose plan](../PLAN-PLAYER-POSES.md), [movement follow-up](../PLAN-PLAYER-MOVEMENT-FOLLOWUP.md). |
| Object handling | Characters can pick up supported objects, uproot plants and drag loads from reachable surface points. Object mass derives from the declaration and is used to calculate effort. While holding a long object, the character can walk sideways and move both palms along it. Released objects and uprooted patches are shared through the world update. [Mass and effort](202612011016-carry-object-mass.md), [root balls](202612011130-root-ball.md), [player guide](../USAGE-JOGO.md), [shared relocation](202612011530-shared-carried-objects.md). |
| Menus, graphics and chat | Garden and office reuse the game panel. Live graphic settings use sliders where supported and persist in browser storage. The room chat starts collapsed by default. Both startup expansion and temporary message previews when collapsed are user preferences and default to off. The in-game mission entry was removed by request; the missions API remains available. [Player guide](../USAGE-JOGO.md), [environment and mission API](../USAGE-ENVIRONMENTS.md), [Graphics plan](../PLAN-GRAPHICS-RENDERER.md). |
| Graphics migration | The opt-in Graphics worker runs the garden and the walkable office, including shared presence, movement, edited terrain, workshop placement, terrain quality settings, gathering and digging audio. Babylon is the default, and Graphics startup failure falls back to Babylon WebGL. The Graphics main-thread test scene has its own entry point at `/graphics-game?render=main`. [Renderer plan](../PLAN-GRAPHICS-RENDERER.md), [placements and props](202612020330-graphics-renderer-placements-and-props.md). |
| Office cast | The authored scene accepts a roster, assigned positions and exchanges. It draws skinned, standing and seated characters with portrait badges, names, tasks, eyewear and hairstyles. The latest detailed Graphics groom animates 100,000 strands on the nearest qualified head; the simpler haircut handles the wider view. Exchange lines follow the characters and titles appear within 3 m of an endpoint. [Scene contract](../USAGE-ENVIRONMENTS.md), [full-density hair](202612040247-graphics-cast-strands.md), [latest curly-hair work](202612040320-coily-fiber-lookdev.md). |

### Other open workstreams

- The [player movement plan](../PLAN-PLAYER-MOVEMENT-FOLLOWUP.md) requires the
  maintainer's judgment of walking, turning and jumping. Use the separate
  [pose plan](../PLAN-PLAYER-POSES.md) for specific posture work and the newer
  floor-descent activity for evidence. The older plan's next-action text predates
  that delivery.
- [JavaScript to C#](../PLAN-JS-REMAINDER.md) follows the renderer migration.
  The renderer change, multitasking experiments and native desktop executor
  have their own pending checkpoints in the [Graphics plan](../PLAN-GRAPHICS-RENDERER.md).
- [Engine extraction](../PLAN-ENGINE-FOR-OTHER-GAMES.md), local Guardian model work,
  and creature AI are tracked in the [plan index](../README.md). An embedded
  office cast exercises an entry point for outside game data. The engine split
  and packaging remain planned.

## Validation and delivery

- The Chromium matrix covered Graphics and Babylon. Office cast, office navigation,
  shared presence, collection, undo, tunnels and several UI scenarios passed in
  both. The isolated Graphics streaming test passed in worker and main modes.
  Some main-thread and worker results use separate entry points. See the full
  [matrix](202612040310-graphics-renderer-parity.md).
- In the native-resolution garden under the Standard settings, Graphics measured
  56.2 FPS with 19.1 ms p95 in clear weather, and 55.5 FPS with 20.0 ms p95 in rain.
  The fixed-daylight control measured 28.0 and 27.2 FPS. The reported Graphics
  output pass was about 25–30 ms in that control. Other builds ran during some
  trials. Reproduce this measurement in isolation before attributing the cost.
- `main` included the office exchange links (`98103f2`), the subsequent hair
  changes through `8cc0e86`, and the parity report (`9a9365c`). The GitHub Pages
  build manifest returned `b3823b85ba3bbcb2cb77b19cdeeec86594824e19` at the handoff
  check. The source and published revisions were different at that time.
  [Public build manifest](https://sufficit.github.io/sufficit-game-ultima/build.json)
- Use the [.NET 10 Release build](../../README.md), regenerate the model and asset
  catalogs if needed, and publish both the terrain worker and the Blazor page
  with `-p:UltimaAot=true` for comparable browser tests. Browser scenarios are
  listed in [`WorldCollisionE2E/Program.cs`](../../tests/WorldCollisionE2E/Program.cs).
  Use `ULTIMA_SITE` for the local site, `ULTIMA_RENDERER=graphics|babylon` where
  supported, and a disposable loopback API for scenarios that mutate the world.
- Keep new game logic in C#. Reuse the existing UI components and shared world
  contracts. Preserve verified asset hashes and fallbacks. Keep each C# class in
  its own file and check the 400-line policy. Validate authorized changes before
  committing and pushing directly to `main`. Inspect current worktrees and
  preserve parallel work. Confirm publication separately from the push.
