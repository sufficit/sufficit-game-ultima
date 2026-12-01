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

## Checkpoints

1. Pending. **Boundary.** Classify every engine file as engine or Ultima
   content, and list the exports and static state each side needs. Output: a
   table in this plan and the proposed project split.
2. Pending. **Friction run.** Before changing anything, have an agent try to
   build the second game against the engine as it is, with a fixed brief and a
   time limit. Output: the list of blockers, ordered by how early they stop the
   work. This decides the order of the next checkpoints.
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

Next action: checkpoint 2, the friction run. It needs the maintainer to choose
the brief for the second game (genre, size) and where its repository lives.

## Risks

- Checkpoints 3 and 4 touch files that the renderer and JavaScript migrations
  are also changing. They should follow the state of those plans, not race them.
- A second game that only reuses the walking character proves little. The
  brief should need at least one thing Ultima does not have.
