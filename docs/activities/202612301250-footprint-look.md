# How boot prints look, in the engine

Step 1 of [three views](../PLAN-VIEW-LEVELS.md): the 3D scene held how many boot prints there are and how they look.

- `WorldFootprintLook`, in the engine's simulation, gives the number of prints, the steps of opacity and the part of
  the picture that holds each variant. Same values and formulas.
- `GraphicsFootprints` only builds the meshes and the materials.
- `WorldFootprintLookChecks` adds 3 checks.

No behaviour change is intended. Not compiled when this record was written.
