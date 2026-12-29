# The garden's objects in one place, without the 3D scene

Step 1 of [three views](../PLAN-VIEW-LEVELS.md): the engine decides when the player's collision is built again.

- `WorldGardenObjects` holds the scattered copies, the placed objects and the roofs of excavations.
- It builds the player's collision from them when one changes or when the player gets a new body.
- The 3D scene says what changed and which copy is being carried. No behaviour change is intended.
- `WorldGardenObjectsChecks` covers changes, roofs, a carried copy and a new body.

Still in the scene: choosing when to load, build and scatter models. Not compiled when this record was written.
