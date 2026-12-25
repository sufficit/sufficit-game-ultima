# Player obstacles outside the 3D scene

Third part of step 1 of the [three views plan](../PLAN-VIEW-LEVELS.md).

## Changed

- `ObstacleShape` holds an object's triangles and computes its collision circles, steps and camera ray.
- `PlayerObstacles` holds the list of blocking objects and camera blockers. Neither uses a renderer type.
- `GraphicsObstacleShape` only reads triangles from drawn meshes.
- The Graphics scene lists the copies it shows. Formulas and their order are intended to be unchanged.

## Still in the scene

- Which copies exist and are shown, so the obstacles still depend on what the view loaded.
- Dragging objects and the order of the frame.

## Validation

Three checks added to `GraphicsObstacleChecks`. Not compiled or tested when this record was written.
