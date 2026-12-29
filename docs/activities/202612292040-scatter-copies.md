# Scattered copies in the engine

Step 1 of [three views](../PLAN-VIEW-LEVELS.md): the garden's scattered copies no longer live in the renderer.

- `WorldScatterSet` holds each copy's place, its rest on the ground, whether a player moved it and whether it is shown.
- `TerrainScatter.All` runs a whole scatter plan; the scene had its own loop.
- `PlayerObstacles.Add` takes a whole set and skips hidden copies and the one being carried.
- `GraphicsScatterSet` derives from the engine set and only draws it.

Still in the scene: the obstacle shapes, read from drawn meshes, and the objects placed on the map. Behaviour is meant
to be unchanged. `WorldScatterSetChecks` covers the set without a renderer. Not compiled when this record was written.
