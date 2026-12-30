# Effects that must not rebuild the scene

An acceptance rule of [three views](../PLAN-VIEW-LEVELS.md): a test fails when an effect makes the scene rebuild every
frame, as footprints did. Boot prints and step dust already had that test.

- `SceneParts`, in the tests, lists nodes, meshes, copies, materials and their base colour.
- The colour check is stricter than the renderer: a new colour on a common material is updated in place. Only materials
  with alpha cut-outs or transmission rebuild the scene for it.
- Rain splashes, falling flowers and bent shrubs now play and must leave that list as it was built: 3 checks.
- `GraphicsFallingFlowerChecks` also checks that a flower that fell and rested is no longer drawn: 1 check.

Tests only; the game does not change. Other effects of the scene are not covered. Not compiled when this record was
written.
