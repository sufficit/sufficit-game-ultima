# Placed objects in the engine

Step 1 of [three views](../PLAN-VIEW-LEVELS.md): the objects placed on the map no longer live in the renderer.

- `WorldPlacedObjects` holds each object's place, its rest on the ground, whether it was collected and what it blocks.
- The scene draws them and gives the engine each shape, read from the loaded model the first time it is needed.
- Placed koi swim only in the drawing; the engine keeps the point where they were placed.

Still in the scene: reading the obstacle shapes from the models. `WorldPlacedObjectsChecks` covers the rules without a
renderer. Not compiled when this record was written.
