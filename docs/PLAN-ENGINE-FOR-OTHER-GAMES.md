# The engine as a base for other games

Objective: make Ultima's engine something another game can be built on, by an
agent, through code and through the API, and prove it with a second small game.
The maintainer stated on 2026-11-30 that this is the project's main purpose:
an easy and efficient engine for other games, built with AI and via API.

## Where it stands (measured 2026-12-01)

- The engine is one WebAssembly executable project, `engine/Ultima.Terrain`:
  169 C# files (76 player, 43 browser exports, 29 world, 19 terrain). It also
  compiles `app/Terrain/*.cs` and references `models/Ultima.Models.Core`.
- It talks to the renderer through 195 `[JSExport]` methods on one static
  class, `BrowserExports`, with single-player state in static fields. The
  browser side calls 138 of them from 9,117 lines of JavaScript in 48 files.
- 22 engine files name the garden or the Guardian. Movement, pose, camera and
  contacts do not; terrain content, scatter and world rules do.
- It is source in this repository, not a package. Another game has to copy it.
- The HTTP API is the garden's: sessions, map, edits, events, commands, the
  character body and the Guardian dialogue. There is no route to define a game:
  entities, rules, goals, characters.
- The renderer is moving from Babylon.js to Sufficit.Graphics
  ([plan](PLAN-GRAPHICS-RENDERER.md)), and JavaScript logic is moving to C#
  ([plan](PLAN-JS-REMAINDER.md)). Both reduce what a second game has to copy.

## Acceptance criteria

1. A second game, in its own repository, runs on the engine without copying
   engine source: it references packages or a submodule with a stated boundary.
2. An agent with the `game-development` skill builds that game from a one
   paragraph brief. The record lists every point where it stopped or guessed.
3. The game defines its own world, rules and characters through documented
   entry points, in C# or through the API, not by editing engine files.
4. Ultima itself runs on the same boundary, with its content outside it.

## Measures of "best and most efficient" (2026-12-25)

The owner asked for the best and most efficient C# game engine. That claim needs
numbers, so it stays unproven until every row has a result on named hardware.

| Measure | Target | How it is measured | State |
|---|---|---|---|
| Frame time | 16.7 ms or less at p95 | [Desktop benchmark](USAGE-DESKTOP-BENCHMARK.md), same scene and window; the `?gpuTiming=1` panel shows the p95 of the scene's last 600 frames, timed where the scene draws, and the page's | No scene p95 yet on the owner's GTX 1050 Ti. On 2026-12-25 (`04c18d5`, still scene, 1536x730, shadows on) it averaged 60 fps with 14.8 to 17.3 ms of GPU time |
| Memory reserved by the simulation step | 0 bytes per frame | `EngineFrameBudgetChecks`, `PlayerStepBudgetChecks`, `CharacterRigBudgetChecks`, `CharacterSkinBudgetChecks`, `WorldDragSessionChecks`, `WorldTileWindowChecks` and `WorldFramePaceChecks`, on every CI run | Core classes, the walking player's whole step, the drag step, the search for the next ground or grass tile, the scene's character rig and the player's dressed avatar covered; the rest of the scene is not |
| Same input, same result | Identical body on every frame | `PlayerReplayChecks`, on every CI run | Walk, run, turn and jump over the generated relief, within one process and with the same jump seed; other machines and dragging are not compared |
| Simulation without a renderer | No renderer type in the player's step | Code review of the step | Walk or drag choice, facing, gait, support, jump, camera and the held object run in the engine; the scene measures palms and obstacles |
| Comparison with other engines | Equal or lower p95 for an equivalent scene | [Comparison protocol](PLAN-ENGINE-COMPARISON.md): same computer, browser, resolution and scene | Protocol proposed; nothing measured |

## Checkpoints

1. Proposed 2026-12-25. **Boundary.** The [table and project split](#boundary-proposed-2026-12-25)
   below come from a scan of names, asset ids and declared types. The compiler
   has not confirmed them; checkpoint 3 does.
2. Done 2026-12-25 by reading only, on `c2f797a`. **Friction run.** An agent
   followed the brief below through the code without building anything. Output:
   the [ordered blockers](#friction-run-2026-12-25).
3. Pending. **Split.** Move the engine side into its own project, with Ultima's
   content in a second one that depends on it. No behaviour change; RulesSmoke
   and the browser scenarios stay green.
4. Pending. **Entry points.** Replace the content the engine assumes (the
   garden catalog, the scatter, the Guardian) with registration: a game supplies
   its environment, assets, characters and rules.
5. Pending. **Distribution.** Publish the engine side as packages, as
   Sufficit.Graphics is, or document the submodule path if packages are not
   wanted yet.
6. Pending. **Second game.** Repeat the friction run against the split engine
   and ship the result as a public demonstration.
7. Pending. **API.** Decide with the maintainer which game definition belongs
   in the HTTP API (for agents working remotely) and which stays in code.

Next action: blocker 4 of the friction run. Checkpoint 6 still needs the
maintainer to say where the game's repository lives and who may see it.

## Friction run (2026-12-25)

A game made only of data (an authored scene and a cast) gets as far as the
characters' states, with the garden still built in. A game with its own C#
content stopped at its first type. Blockers, by how early they stop the work:

1. **No engine type was public.** Now the content contract is: `WorldContent`
   and `Use`, `WorldItemCatalog`, `WorldItem`, `WorldItemBlocking`, `WorldRules`,
   `WorldCast`, `WorldScenery` and `WorldScatterLimits`. `Ultima.Content` lost its
   access to the engine's internals, so the compiler checks that this is enough.
2. **The executable always registered the garden.** Now the build picks the content:
   `-p:UltimaContentProject=<full path>` names a project with a public
   `Ultima.Terrain.GameContent`, and the garden is the default. The CI builds the
   engine with `tests/Fixtures/OtherGameContent` instead; that content was not played.
3. **The page's catalog needed a default environment with terrain.** Now the
   default can be an authored scene, and the first page opens it.
4. **States share one posture.** Only `working` sits; waiting, queued and away
   stand alike and differ by the colour of the dot.
5. **The task label has no "since when"** and follows the body, not the desk.

Not blockers, but guessed: the list of files a page needs, `start` against
`startHost`, and the `desk`, `station`, `lounge`, `reception`, `slide` and `spot`
fields of a scene. `WorldCast` still requires one guide and one companion.

## Boundary (proposed 2026-12-25)

Scan of `engine/Ultima.Terrain` and `app/Terrain`: 309 C# files, 226 `[JSExport]`
methods. "Mixed" means a general rule and Ultima's data share the file.

| Group | Files | Exports | Side | What ties it to Ultima |
|---|---|---|---|---|
| `Player*` | 86 | 0 | Engine | `PlayerCharacterSpace` reserves ids for one guide and one companion |
| `Terrain*` | 19 | 0 | Engine | `TerrainScatterPlan` reads its limits from the game's `WorldScenery` |
| `World*` | 39 | 0 | Mixed | The content files listed below |
| `app/Terrain` | 8 | 0 | Mixed | `TerrainPalette.Geology` fixes the garden's water level; the server compiles it too |
| `Graphics/` | 107 | 20 | Mixed | Guardian rig, villager and wanderer, lantern, bush, lawn, skin assets |
| `BrowserExports*` | 47 | 206 | Mixed | Static state, and names such as `MoveGardenDrag` |
| Other | 3 | 0 | Engine | Nothing |

**Ultima content inside engine files**, to become data a game supplies:

- Item tables: sizes, density, blocking and names now come from one definition
  per item in `WorldGardenItems`, read through `WorldItemCatalog`. What is
  scattered is in `WorldGardenScenery`, read through `WorldSceneryPlan`,
  with the limits of pines, loose stones and workshop items.
- Rules: the talking distance, the lantern reach, the map range and the
  collection messages are in `WorldGardenRules`, read through `WorldRules`.
  `WorldLanterns` still takes its ranges from the lantern model.
- Characters: the models, places and dialogue names of the player, the guide
  and the companion are in `WorldGardenCast`, read through `WorldCast`. The
  scene still draws exactly one guide and one companion.
- Scene: the lantern and bush files.

`WorldContent` joins the items, rules, characters and scenery of one game, and
`WorldContent.Use` replaces them in one step at start; a test does it. The
engine has no default content. The content is one per process.

**Static state** sits in `BrowserExports`: one `WorldSession` and one
`PlayerSession`, plus reused result buffers. It allows one world and one player
per process. A second game can run with that, but a test cannot run two worlds
side by side until the state belongs to an object. The drag is the first part
moved: `WorldDragSession` owns one grip and its palms.
`WorldGround` owns the surface, tunnels, palette, edit journal, visible ground and
trodden grass of one world, and limits the camera against them; a test keeps two
of them side by side.
`WorldSession` owns that ground plus the light, characters, scattered scenery,
footsteps, lamps, build tool and draw pacing; a test keeps two worlds side by side.
The scene receives both sessions and reads the ground, edits and build tool from
them. Lifting, holding and putting down objects, the remote players, the input, the
camera, the dressed avatar (legs, cloth, poses, actions) and the whole step (walk, drag,
gait, balance, support, jump) also come from the player session, as do the grip on a
heavy load and the palms resting on it. The HUD, radar, map marks, tunnel roofs and
collecting read the world session and the rules directly, and so do the grass, terrain
painting, edits, footprints, dust and scattered scenery. The cast, player body, step
surfaces and authored scene setup come from the sessions too: the scene no longer calls
`BrowserExports`, which only starts it and serves the page.
`PlayerSession` owns the body, movement, feet, posture, ledge, outfit, balance,
nearby characters, input, camera, carried load and drag of one player; a test keeps two players side by side
and steps both in one world.

**Proposed projects**, each depending only on those above it:

1. `Engine.Simulation`: `Player*`, `Terrain*`, the general `World*` rules and
   the shared terrain code. No renderer and no browser type.
   Started as `engine/Ultima.Simulation`: the game, the terrain module and the rule
   checks reference it. It holds its own sources; the code shared with the server stays in `app/Terrain`.
2. `Engine.Graphics`: the scene over Sufficit.Graphics.
   Started as `engine/Ultima.Graphics`: it sees the simulation, but no game content
   and no export. It holds its own sources; the environment records stay in `src/Environments`.
3. `Ultima.Content`: item tables, characters, lanterns and the garden's settings.
   Started as `content/Ultima.Content` with `WorldGarden*`. The engine has no default
   content: `BrowserExports.Content.cs` supplies the garden when the program loads.
4. `Ultima.Browser`: the exports and start-up. It hands the content to the engine.

Order inside checkpoint 3: item tables first, because they have tests and no
state; then character ids; then the static state; the project files last.

## Brief for the second game (maintainer, 2026-12-01)

The second game is the operator's office: a walkable office where the
operator's AI agents are the characters. Walking in, the operator sees which
agents are working, what each is working on, and which are talking to each other.

- **One character per agent**, with the agent's name and avatar, at its own desk.
- **State read from the body**: working at the desk, waiting for a decision,
  queued, paused, away. No panel has to be opened to tell them apart.
- **The task in the world**: a label over the desk with what the agent is doing
  and since when; approaching the agent shows the detail.
- **Conversations as movement**: when one agent hands work to another or asks
  it something, they meet (meeting room or one walks to the other's desk) and
  a link between them stays visible while the exchange is open.
- **Live**: the office follows an activity feed; a change appears without reloading.

What this needs that Ultima does not have, which is the point of the exercise:

1. A roster of characters defined from outside the engine, by data, each with
   an identity, a place and a state that changes over time.
2. Character states that drive animation and placement (sit and type, stand and
   wait, walk to another character) from an external signal, not from player input.
3. Labels and links anchored to characters in the world.
4. A generic **presence contract** the game reads: characters, their state and
   task, and the open exchanges between them, as a snapshot plus a stream. The
   source of that data (an agent orchestration service, a ticket system, a
   build farm) is an adapter outside the engine and outside this repository.

Status (2026-12-02): needs 1 to 3 have a first form in the engine, the
[scene cast](USAGE-ENVIRONMENTS.md#characters-from-outside-data): a roster handed in as data, seats and
meeting places declared by the scene, the engine walking characters around the furniture, and a task label
under each name. The office game embeds the engine in a frame and hands it the cast, so it copies no engine
source. Sitting while working, the link between two characters and the realistic avatar came later; what is still
missing is in the [friction run](#friction-run-2026-12-25). [Record](activities/202612020330-scene-cast.md)

Ultima already has a walkable office environment with a mission board
([environments](USAGE-ENVIRONMENTS.md)); it is the starting scene, not the game.

## Risks

- Checkpoints 3 and 4 touch files that the renderer and JavaScript migrations
  are also changing. They should follow the state of those plans, not race them.
- A second game that only reuses the walking character proves little. The
  brief should need at least one thing Ultima does not have.
