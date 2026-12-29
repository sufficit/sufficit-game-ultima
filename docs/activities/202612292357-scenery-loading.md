# The standard scenery loads in the engine, not in the 3D scene

Step 1 of [three views](../PLAN-VIEW-LEVELS.md): the engine decides when to load and plant the standard scenery.

- `WorldSceneryModel.PlantStandardAsync` loads the models in catalog order and plants each one when its file arrives.
- The 3D scene receives each planted model and draws it. No behaviour change is intended.
- `WorldSceneryModelChecks` covers the order, a missing model, and the seed, ids, shape and reach of the copies.

Still in the scene: when to build the pines and boulders generated in C#, the workshop's scatters and the models of
placed objects. Not compiled when this record was written.
