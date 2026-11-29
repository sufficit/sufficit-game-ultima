# Landing on authored furniture

## Investigation

The reception coffee table at (X=6.65, Z=5.18) has a solid top at
0.416 m. On the previous public build, the jump rose to 0.590 m and
returned to floor height at Z=4.664 m. The posture solver only knew
about the terrain and foot-step support on descent. The ceiling query
could also consider the underside of nearby furniture below head level.
The first online validation found a late approach that passed the side
threshold while above the top, then reached Z=4.93 m below it.

## Changes

- The C# solver takes the highest visible authored top beneath the
  previous feet position as a descent candidate. The avatar keeps
  the absolute landing height for standing and launching another jump.
- Grounded support persists until the movement footprint leaves the
  edge. The avatar then starts falling from its current height.
  Movement collision uses the physical feet height during jumps and
  on elevated support. Movement-only colliders cannot catch a landing.
- The ceiling sweep uses the head height. The camera follows the
  stable support, and the imported skin uses the same elevation for
  foot alignment and low postures.

## Validation and delivery

RulesSmoke, 16 JavaScript tests, terrain WASM and the Release client
passed. The table, office, planter, posture and uneven-terrain browser
scenarios passed locally in both WebGL renderers. A fixed-step regression
covers descending with the body over the edge before the center arrives.

The [table browser test](../../tests/WorldCollisionE2E/OfficeTableJump.cs)
checks horizontal blocking before jumping, arrival on the tabletop,
the deformed boot soles, a second jump in place and a return to floor
height. It passed on the exact
[GitHub Pages build](https://github.com/sufficit/sufficit-game-ultima/actions/runs/46295835089)
`74047a8c5b389521306f381e400f71ae863ed783` in both renderer modes.
The boot soles settled approximately 0.416 m above the floor.
