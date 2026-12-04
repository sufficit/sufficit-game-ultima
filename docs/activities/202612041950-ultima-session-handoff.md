# Ultima session handoff: JavaScript to C# through the Graphics renderer

Recorded on 2026-12-04 in America/Sao_Paulo, at `main` `2594ef9`. It supersedes the status section of the
[earlier handoff](202612040323-ultima-session-handoff.md). That handoff remains the reference for the cast, hair and
frame-pacing work.

## Investigation

### Request

On 2026-12-01 the maintainer set the goal "siga até migrar todo o javascript possível para c#". On 2026-12-04 the
request became "porte tudo" and then "documente tudo". JavaScript stays only where WebAssembly cannot reach the
browser API directly; the reasoning is in [the remaining JavaScript plan](../PLAN-JS-REMAINDER.md). Most of the
remaining JavaScript is Babylon.js scene code. It can leave only when the Sufficit.Graphics scene covers its features
and the maintainer switches the default ([renderer plan](../PLAN-GRAPHICS-RENDERER.md), checkpoint 10).

### Where things stand

| Area | State |
| --- | --- |
| Game page on Graphics | The game page runs on the Graphics scene. `index.html` chooses the default with the meta `ultima-renderer` (`babylon` today), and `?renderer=graphics` or `?renderer=babylon` overrides it. The page keeps its interface, model loader, live session and input bridge. `Index.GraphicsRenderer.cs`, `GraphicsHost`, `graphics-game.js` (`startHost`, `hostCall`, `hostQuery`). |
| Calls from the page | Freeze and dialogue partner, speech, reset, saved pose, world clock, weather, build tools, collected resources, camera views, single world ops, world edits and placements, peer-to-peer players, body profile and identity reach the scene as world kinds (`GraphicsGameScene.World.cs`). |
| Probes | Scenarios ask through `window.game` and `game.probe(name, …)`. The scene answers in `GraphicsGameScene.Probes.cs` with the same response shapes as Babylon.js. Both renderers answer `project`, `lightingStatus`, `playerState` and `cameraState`. |
| World and gameplay | Terrain streaming and edits, tunnels, water, carves, scatter, tint, lanterns, weather, sun and moon, grass, collecting with preview, digging and gathering, labels, world HUD. Details are in the plan's checkpoints 3 to 9 and the activities linked there. |
| Characters | Procedural bodies for NPCs and remote players. The player has the anatomy rig and the dressed avatar ([player avatar](202612041945-graphics-player-avatar.md)): skinned gait, feet, postures, authored poses, actions, garments (variants, complexion images, fabric morphs, scarf), finger curls, arm clearance and the supine rest fit. Only the eye colour is missing. |
| Rules moved out of `game-core.js` in this workstream | Item names of collected objects (`WorldResourceLabels`, export `ResourceLabel`). |

### Scenario status on the Graphics path

These are local Release AOT runs with a real GPU and a loopback API. They are not checks of the published build.

- **Passed:** `backpack`, `world-undo`, `tunnel`, `clock`, `hud-status`, `character-profile`, `mobile-layout`,
  `local-preferences`, `guardian-turn-acceptance`, `input-devices`, `graphics-host`, and `graphics-game` (worker).
  Other sessions recorded camera, input, office, shared presence and workshop scenarios in
  [the parity report](202612040310-graphics-renderer-parity.md).
- **Failing:**
  - `garden` and `dialog-log` fail at the Guardian provider message. `garden` fails at the same point on Babylon.js
    in the local setup.
  - `terrain-cache` reads the Babylon.js OPFS chunk cache.
  - `terrain-seams`, `browser-services` and `shared-environment` read Babylon.js objects or state that the scene
    does not report.
  - `camera-views` failed here with `game is not defined`, but the parity report marks it as passing. This was not
    reconciled.
  - `world-undo` failed once in twelve runs while waiting for the server to confirm an edit. The cause was not
    investigated.

### JavaScript inventory on 2026-12-04

There are 59 files and 11,983 lines in `src/wwwroot/js`. On 2026-12-01 there were 45 files and about 10,600 lines.
The office cast and Graphics hosts added files in the meantime.

| Group | Files |
| --- | --- |
| Babylon.js scene | `game-core.js` (3,475), `character-rig`, `character-skin-preview`, `character-appearance`, `character-arm-clearance`, `character-rest-pose`, `game-placements`, `game-canopy`, `game-grass`, `game-ground-lawn`, `game-grass-contacts`, `game-water`, `game-crowd`, `game-path-effects`, `game-carry`, `game-palm-contact`, `game-cast`, `cast-*`, `game-excavation`, `game-graphics-effects`, `game-shrub-*`, `game-vegetation-view`, `environment-geometry`, `graphics-preview-*` |
| Browser bridge, kept thin | `game.js` (736, at its ceiling), `net.js`, `voice.js`, `ai-cpu.js`, `mouse-look`, `gamepad-input`, `touch-wheel`, `browser`, `startup`, `live`, `dialog-log`, `backpack`, `player-identity`, `assets`, `world-hud`, `game-worker`, `worker-frame-clock`, `graphics-game`, `graphics-worker`, `graphics-ground-tiles`, `graphics-cast-portraits`, `scene-embed` |
| Guardian memory, deferred | `guardian-memory.mjs`, `local-storage-memory.mjs`, `guardian-genius.mjs`, `room-presence.mjs` |

## Changes

### Resume here

1. **Avatar remainder** ([limitations](202612041945-graphics-player-avatar.md#limitations)): the eye colour. Garments,
   fingers, arm clearance and the rest fit were done after this handoff was first written. Then compare one gait,
   posture and dance frame numerically with Babylon.js.
2. **Carrying and palm contact** (`game-carry.js`, 372 lines; `game-palm-contact.js`, 249 lines). The engine
   already holds the rules: `CarryKind`, `CarryMass`, `CarryRootBall`, `CarryGripRadius`, `BeginCarry`,
   `AdvanceCarry`, `CarryGripClosure`, `CarryDropSite`, `CarryDropHeight`, `BeginGardenDrag`, `MoveGardenDrag`,
   `CarryBarePatch` and the drag branch of `PlaceSkin`. The JavaScript keeps the per-object state and moves
   Babylon.js meshes.

   On Graphics the garden objects are copies in a scatter's instance list (`GraphicsScatterSet`). The copy must
   leave the list and become a node of its own while it is carried, and then rejoin the list or stay a node once
   placed. The other session's per-instance visibility (`82ed96d`) keeps the indices stable, so hiding the copy and
   drawing a node in its place should not renumber the resource ids. The shared `relocate` ops must also move
   copies that were never carried in this client. Start with lifting and placing, then dragging, uprooting, the
   bare patch and palm contact.
3. **Remaining scenarios on neutral probes.** Port `terrain-seams`, `browser-services` and `shared-environment` the
   way `backpack` was ported: keep the Babylon.js reading for that renderer and add a `game.probe` for Graphics.
   Reconcile `camera-views`.
4. **Vegetation and sky.** Planted lawn, canopy, distant grass ring, sky dome, moon phase and crowd.
5. **Checkpoint 10 with the maintainer.** Switch the `ultima-renderer` default. Then remove the Babylon.js scene files
   and their node tests, and convert both plans into activities.

### How to verify

- Publish the terrain worker and the page with `-p:UltimaAot=true`. Generate the model and asset catalogs
  (`scripts/build-models.sh`, `scripts/build-assets.sh`). Serve the publish locally with a loopback `UltimaServer`.
- Run the scenarios from `tests/WorldCollisionE2E` with `ULTIMA_SITE`, `ULTIMA_API`, `ULTIMA_MODE=worker` and Chromium
  flags for a real GPU. To use the Graphics default for scenarios that build their own address, set
  `ultima-renderer` to `graphics` in the published `index.html`. The local run scripts do this when
  `ULTIMA_RENDERER=graphics`.
- `graphics-host` is the end-to-end check for the game page on Graphics. Set `ULTIMA_CAPTURE` and
  `ULTIMA_CAPTURE_VIEWS` to write screenshots.

## Validation and delivery

Every commit listed in the activities was validated locally with RulesSmoke and Release AOT browser runs. Each was
pushed to `main` after rebasing over parallel work. One `docs/README.md` conflict was resolved by keeping both
sessions' lines.

Nothing from this workstream was checked on GitHub Pages in this session. Babylon.js remains the default renderer.
