# The map's objects are read and ordered in the engine, not in the 3D scene

Step 1 of [three views](../PLAN-VIEW-LEVELS.md): the engine reads which objects the map asks for and in what order.

- `WorldPlacementRequest.Read` turns the server's list into requests, nearest to the player first.
- The 3D scene loads and draws them in that order. No behaviour change is intended.
- `WorldPlacementRequestChecks` covers the order, ties, objects without a position and incomplete entries.

Still in the scene: the replacement of placed objects, and the workshop's scatters. Not compiled when this record was
written.
