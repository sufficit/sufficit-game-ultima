# The engine stands the map's objects

Step 1 of [three views](../PLAN-VIEW-LEVELS.md): putting an object of the map in the garden no longer depends on the 3D scene.

- `WorldGardenObjects.Place` rests the object on the ground, hides a collected one and starts its collision in one call.
- `WorldPlacedObjects.Asset` replaces the scene's own list of assets by uid.
- The scene still loads the models and draws each object where the engine stands it.
- `WorldPlacementStandChecks` covers it without a view. No behaviour change is intended.

Not compiled when this record was written.
