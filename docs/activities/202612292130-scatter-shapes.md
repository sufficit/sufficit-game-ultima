# Shapes of scattered models without the 3D scene

Step 1 of [three views](../PLAN-VIEW-LEVELS.md): the engine decides what a scattered model blocks.

- `WorldModelLibrary.Scattered` returns a loaded model as one mesh at its world size, with its collision shape (when the
  rules say it blocks) and its reach on the ground. The standard scenery and the workshop both use it.
- The 3D scene only draws the mesh and passes the shape on; no behaviour change is intended.
- `WorldModelLibraryChecks` covers a solid catalog model, a refused one and one received while the game runs.

Still in the scene: choosing when to load, and the shapes of placed objects and of models generated in C#. Not compiled
when this record was written.
