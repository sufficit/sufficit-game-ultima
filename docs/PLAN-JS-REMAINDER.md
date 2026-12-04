# Remaining JavaScript to C#

Objective: move every piece of JavaScript that C# can own into the engine or the Blazor app, requested by the
maintainer on 2026-12-01 ("siga até migrar todo o javascript possível para c#"). Continues
[JavaScript logic to C#](activities/202611302218-js-to-csharp.md), which moved the game rules.

What stays in JavaScript, because WebAssembly cannot reach it directly: calls into browser APIs (DOM events,
canvas and image decoding, WebRTC, speech, audio, storage, fetch, workers, OffscreenCanvas transfer) and the
Babylon.js scene code until the Sufficit.Graphics renderer replaces it ([renderer plan](PLAN-GRAPHICS-RENDERER.md)).
Those files shrink to thin calls; the decisions move.

## Inventory (2026-12-01, 45 files, about 10,600 lines)

| Group | Files | Route |
| --- | --- | --- |
| Babylon.js scene | `game-core.js`, `character-*`, `game-placements`, `game-canopy`, `game-grass`, `game-ground-lawn`, `game-grass-contacts`, `game-water`, `game-crowd`, `game-path-effects`, `environment-geometry`, `graphics-preview-*` | Logic still inside them moves to C# here; the scene code goes with the renderer plan |
| Pure logic | `game-grass-model`, `game-lawn`, `game-shrub-contact`, `game-shrub-material`, `game-vegetation-view`, `room-presence`, `guardian-memory`, `local-storage-memory` | Move to C# |
| Browser bridge | `game.js`, `net.js`, `voice.js`, `ai-cpu.js`, `mouse-look`, `gamepad-input`, `browser`, `startup`, `live`, `dialog-log`, `backpack`, `player-identity`, `assets`, `world-hud`, `game-worker`, `graphics-*` | Move the decisions, keep the browser calls |

On 2026-12-04 the folder held 59 files and 11,983 lines. The office cast and Graphics hosts added files. The
current grouping and the status of each Graphics scenario are in the
[session handoff](activities/202612041950-ultima-session-handoff.md).

## Checkpoints

1. Done. World edit journal: `WorldEditJournal` (with `WorldEditOp`) keeps the sculpts, paints, carves and tunnels,
   applies them to the surface, volumes and palette, and returns the dirtied brushes; `game-core.js` only rebuilds the
   chunks they touch (`ReplaceWorldEdits`, `ApplyWorldEdit`, `WorldEditTouchesChunk`, `SyncWorldPaints`). The water
   discs and carve roofs read the server objects back (`WorldWaterPaints`, `WorldCarves`). RulesSmoke
   `WorldEditJournalChecks`.
2. Done where it is logic. `TerrainGrassModel` builds the grass ribbons (`game-grass-model.js` and its node test
   removed); `TerrainLawnTemplate` and `TerrainLawn` prepare and tile the lawn strip (`game-lawn.js` keeps the Babylon.js
   mesh read and buffer unpacking); `WorldShrubContact` tracks shrub pressure and finds the leaf anchors. The node tests
   moved to RulesSmoke (`TerrainGrassModelChecks`, `TerrainLawnChecks`, `WorldShrubContactChecks`). The shrub material
   and the contact deformation are shader code and the vegetation view wraps the Babylon.js frustum; they go with the
   renderer.
3. In progress. Browser bridge decisions. Done: the map revision order (`MapRevisionGate`, shared by the live session
   and the Guardian workshop; `live.js` only paints, node test moved to `MapRevisionGateChecks`). Kept as browser
   glue: the preference whitelists in `game.js` (read before the runtime is up), the pointer lock and gamepad polling
   (the engine already maps the buttons), and `room-presence` (WebRTC message routing).
4. Deferred to the Guardian sessions. `guardian-memory.mjs` (the /lembrar and /memorias replies and the prompt
   wrapping), `local-storage-memory.mjs` (search scoring) and `guardian-genius.mjs` (conversation ids and legacy
   adoption over IndexedDB) hold movable logic, but the memory provider is a JavaScript plugin interface by design
   and these files changed three to four hours before this checkpoint under the open Guardian plans. They move when
   those plans settle.
5. In progress. Logic left inside the Babylon.js scene files. Done: lamp receivers (`WorldLampReceivers`, the 16 m
   lamp grid and the six/two closest lamps per mesh), canopy wind bend (`WorldCanopyBend`), boot prints and dust
   (`WorldFootsteps`, `TerrainTrackMasks`), the placement transform (`WorldPlacementTransform`) and the item names
   of collected objects (`WorldResourceLabels`, 2026-12-02). The node tests that
   cover them keep a mirror of the engine rule in their stub, as `garden-light` already did, and RulesSmoke checks the
   C# side. Left with the renderer on purpose, because they are per-frame writes to Babylon.js objects with little
   arithmetic or need the Babylon.js frustum per decision: grass tile streaming, the chunk window, finger binding,
   the shoe lowest point, rain splashes, the legacy grass lean, remote frustum hysteresis and wetness colour ramps.
6. Pending. Validate, publish and convert this plan into an activity. Live verification so far: Pages deployed
   `dce864a` (checkpoints 1, 2, 3 and 5); against it `collision`, `backpack` and `tunnel` (worker and main), `step`,
   `poses`, `terrain-cache`, `clock`, `browser-services` and `input-devices` (worker) passed. Local AOT runs before it
   also passed `world-undo` (worker, loopback server).

Next action: the Babylon.js scene files leave with the [renderer plan](PLAN-GRAPHICS-RENDERER.md) (checkpoints 3 to
10 there). The order is in the [session handoff](activities/202612041950-ultima-session-handoff.md#resume-here).
Checkpoint 6 here comes once the live build is verified.
