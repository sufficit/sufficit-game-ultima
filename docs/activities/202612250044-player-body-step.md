# Player body step outside the 3D scene

Fifth part of step 1 of the [three views plan](../PLAN-VIEW-LEVELS.md).

## Changed

- `BrowserExports.SolvePlayerBody` runs facing, gait, support and jump, and feet height, always in that order.
- `PlayerBodyStep` carries what the step needs from outside: gait clock, conversation partner and running action.
- The Graphics scene calls that step once and poses the rig from its answer. Formulas and order are intended to be unchanged.

## Still in the scene

- The choice between walking and dragging, the gait clock, the running action, carrying and the camera order.
- Which copies exist and are shown, for the obstacles.

## Validation

No check covers the new step yet. Not compiled or tested when this record was written.
