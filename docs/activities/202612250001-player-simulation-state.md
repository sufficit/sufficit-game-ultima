# Player state outside the 3D scene

First part of step 1 of the [view levels plan](../PLAN-VIEW-LEVELS.md): the player's state no longer lives in the
Graphics scene.

- `PlayerSimulation` holds position, heading, support and jump heights, velocity, the frozen flag and the input frame.
  It references no renderer type.
- `GraphicsGameScene` reads and updates that object. The formulas and their order are the same.
- Still in the scene: the movement step (`MovePlayer`), the jump step and the obstacle list.

## Verification

- `PlayerSimulationChecks` in `RulesSmoke`: placement, support height, velocity, frozen input, and a recorded input
  replayed twice on level ground with the same final position.
- Not covered: the replay calls the movement rule directly, not the scene's own step. No frame cost was measured.
