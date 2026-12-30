# The engine decides how one map's objects replace another's

Step 1 of [three views](../PLAN-VIEW-LEVELS.md): the engine decides whether a map fills the garden or replaces it.

- `WorldPlacedObjects.Begin` starts a map: the first fills an empty garden object by object, later ones replace the set.
- `IsCurrent` stops a map when a newer one arrives; `Finish` drops the old set once the replacement is loaded.
- `WorldPlacementRequest.OwnHeight` tells which objects do not follow the ground.
- The 3D scene still loads the models and swaps its nodes. No behaviour change is intended.
- `WorldPlacementTurnChecks` covers filling, replacing, an outdated map and heights.

Still in the scene: the workshop's scatters. Not compiled when this record was written.
