# Generated model shapes without the 3D scene

Step 1 of [three views](../PLAN-VIEW-LEVELS.md): `Ultima.Assets` builds the pine and the boulder from their descriptors,
with what blocks the player and the camera.

- `WorldGeneratedModel` returns each mesh and its shapes. The 3D scene draws and scatters them and reads no shape itself.
- `GraphicsModelBuilder` and `GraphicsShapes` moved to `Ultima.Assets`; neither needs a view.
- No behaviour change is intended.
- `WorldGeneratedModelChecks` uses the real pine and boulder descriptors: names, collision circles, foot triangles and
  the camera passing the crown.

Still in the scene: choosing when to load and build models. Not compiled when this record was written.
