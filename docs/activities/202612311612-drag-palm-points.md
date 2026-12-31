# Where the palms ask to rest on a dragged object, in the engine

Step 1 of [three views](../PLAN-VIEW-LEVELS.md): the 3D scene worked out, in the object's own space, the point each palm
asks for when a drag begins, and where that point stands as the object moves.

- `WorldLoadPlace`, in the engine's simulation, turns points between the world and the load's own space.
- `PlayerDrag.PalmQuery` takes the load's place, the two shoulders and the chosen point, and writes the question that
  `PlayerSession.BindPalms` answers. Same formulas.
- `GraphicsGameScene.DragPalms` still reads the mesh and the drawn shoulders, and mirrors them into engine space.
- `PlayerCarryChecks` adds 2 checks.

No behaviour change is intended. Not compiled when this record was written.
