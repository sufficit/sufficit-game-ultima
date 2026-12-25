# Drag heavy garden objects

## Investigation

The garden already estimated instance mass and rejected lifts above the avatar's
capacity. Its existing relocation event stores the final object position and
restores solid collision when replayed.

## Changes

- Using R, RB or the touch action on a reachable, solid load that is too heavy to
  lift grips it for dragging. Directional input away from the load pulls it along
  the ground. Using the same button releases it.
- [Ground drag rules](../../engine/Ultima.Simulation/WorldDrag.cs) use mass, grip
  capacity, surface friction and the grade of the supported footprint. They block
  collisions for the object, while the ordinary movement solver tests the avatar.
  Travel is applied to the pair only when both can move.
- The object stops with input, retains its orientation and regains its collider
  on release. A displacement emits the existing relocation event. The feature
  runs in the Babylon garden, the default renderer for this release.

## Validation and delivery

- RulesSmoke, the Node suite, the tools build and Release publish passed.
  The existing collision and backpack browser scenarios passed too.
- Chromium main thread and Web Worker moved the same 52.8 kg log 48 cm on nearly
  level grass and 33 cm uphill with 60 fixed simulation frames. Both stopped on
  idle input, then kept the new position and restored collision on release.
  A blocker against one end also stopped the log while the avatar path was clear.
- Implementation [c61a3ad](https://github.com/sufficit/sufficit-game-ultima/commit/c61a3ad).
  The same browser validation passed against
  [GitHub Pages](https://sufficit.github.io/sufficit-game-ultima/) build `0a430039b40f0ec019a6f3d41e3bddaf4464298c`.
