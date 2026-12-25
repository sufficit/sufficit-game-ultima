# Carry garden objects

## Investigation

Garden scatter already registers stable gatherable IDs and solid collision. Carrying uses
the original instance. Workshop placements follow the shared world journal and remain
outside this session-local mechanic.

## Changes

- R on the keyboard, RB on a gamepad, and the Pegar touch button lift or set down one
  object at a time. Approach and face a loose log, stump, small stone or uprootable plant.
- The C# [carry rules](../../engine/Ultima.Simulation/WorldCarry.cs) select a reachable object,
  time the lift and reject obstructed or uneven ground when setting it down. The rig bends
  and closes its hands as the object moves into its grip.
- The [Babylon binding](../../src/wwwroot/js/game-carry.js) moves the original instance
  and restores solid collision at the new site. The backpack still collects resources
  through its existing mode. Carry changes apply within the current garden session.

## Validation and delivery

- Checkpoints complete for the standard Babylon game on the main thread and Web Worker.
- RulesSmoke, all 33 Node tests, the terrain WASM build and the Release publish passed.
- Local Chromium checks covered a log, stone, fern, and shrub, including moving with an
  item, grounding its mesh and restoring solid collision where applicable. Keyboard, RB,
  and the touch button were exercised. The Backpack and collision browser suites passed.
- Implementation [135f6c1](https://github.com/sufficit/sufficit-game-ultima/commit/135f6c1).
  GitHub Pages reported build `e2ae13e5631c6c27993dc9adf8712fa9da15718b`. The log and fern browser checks passed against
  the [production game](https://sufficit.github.io/sufficit-game-ultima/).
