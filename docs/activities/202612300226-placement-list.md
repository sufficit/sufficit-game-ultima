# The engine keeps the map's list of objects

Step 1 of [three views](../PLAN-VIEW-LEVELS.md): the 3D scene no longer keeps or edits the list of placements.

- `WorldPlacementList` reads the map's list and applies the place, remove and customize operations.
- It tells whether the map must be placed again after an operation, and how many placements use a model that arrives.
- The scene still starts the drawing and passes surface edits to the ground.
- `WorldPlacementListChecks` adds eight checks. No behaviour change is intended.

Not compiled when this record was written.
