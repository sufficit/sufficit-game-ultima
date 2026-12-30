# Generated pines and boulders are planted in the engine, not in the 3D scene

Step 1 of [three views](../PLAN-VIEW-LEVELS.md): the engine turns a generated model into planted copies.

- `WorldGeneratedScatter.Plant` picks the plan, the pine's depth in the ground, the seeds and the resource ids.
- The 3D scene receives each planted model and draws it. No behaviour change is intended.
- `WorldGeneratedScatterChecks` covers the depth, the order, the ids, what blocks and where the copies stand.

Still in the scene: the workshop's scatters and the models of placed objects. Not compiled when this record was written.
