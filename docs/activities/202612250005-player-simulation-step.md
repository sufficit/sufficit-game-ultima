# Walking step and jump outside the 3D scene

Second part of step 1 of the [three views plan](../PLAN-VIEW-LEVELS.md).

## Changed

- `BrowserExports.Simulation.cs` reads the input frame, resolves the walking step and advances the jump over a
  `PlayerSimulation`. It uses no renderer type.
- `PlayerSimulation` holds the posture channels and silences the movement axes of a frozen player.
- The Graphics scene calls these functions. Formulas and their order are intended to be unchanged.

## Still in the scene

- The order of the frame (`MovePlayer`), because the gait state belongs to the rig and the feet height comes from it.
- Dragging objects and building the obstacles.

## Validation

Not compiled or tested when this record was written. The game is built by GitHub Actions, not on this machine.
