# Office planter collision

## Investigation

The original office registered the ceramic pot as a solid. Its trunk and
five foliage boxes extended beyond that collider. In the published build,
the avatar's center could reach X=7.494 m when approaching the east
planter at Z=-0.32 m. The clearance regression failed at that position.

## Changes

The [environment catalog](../../src/wwwroot/environments.json) defines four
invisible movement volumes. Each encloses all seven boxes of one planter
and provides clearance for the avatar's moving limbs. The original visual
boxes and materials are preserved. The shared C# sweep distinguishes
visible step surfaces from movement-only barriers. The same sweep
envelope checks restored positions when opening an authored scene.
Positions inside a blocking volume return to the scene entrance.

## Validation and delivery

The new [browser regression](../../tests/WorldCollisionE2E/OfficePlantCollision.cs)
passed in main-thread and worker WebGL. In both modes the avatar stopped
at X=7.339 m, 15.5 cm farther from the east planter. The embedded pose
returned to the entrance at (X=0, Z=5). A catalog comparison verified that
the four volumes cover the 28 unchanged planter boxes.

RulesSmoke and 16 JavaScript tests passed. The Release client and terrain
WASM built successfully. The office and uneven-terrain routes passed
locally in both renderers, including the low solid step. The
[Pages deployment](https://github.com/sufficit/sufficit-game-ultima/actions/runs/46294386506)
served `e285cbfee15297cba5a93040ba70f460b3cf1101`. Both browser modes passed
the planter regression on that exact build.
