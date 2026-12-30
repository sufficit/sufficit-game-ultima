# The engine loads and places the map's objects

Step 1 of [three views](../PLAN-VIEW-LEVELS.md): the 3D scene no longer decides when an object of the map becomes solid.

- `WorldPlacementLoading.RunAsync` loads the models, nearest first, and stands each object in the garden.
- The first map fills the garden object by object; a later one replaces it at once; a newer one cancels it.
- `WorldPlacementModel` tells the view what to draw. Lanterns take their shape from `WorldLanternShape`.
- `WorldLanterns.Settings` reads the lantern's settings from the server's placement, for the engine and the scene.
- `WorldPlacementLoadingChecks` adds six checks. No behaviour change is intended.

Not compiled when this record was written.
