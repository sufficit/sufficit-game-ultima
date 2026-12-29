# Scattered copies planted without the 3D scene

Step 1 of [three views](../PLAN-VIEW-LEVELS.md): `Ultima.Simulation` turns a scatter plan into the place, turn and size
of each copy.

- `WorldScatterCopies.Plant` holds the calculation the 3D scene did. The scene only draws the result.
- No behaviour change is intended.
- `WorldScatterCopiesChecks` compares the copies with the plan and checks the ones resting on their lowest point.

Still in the scene: choosing when to load, build and scatter models. Not compiled when this record was written.
