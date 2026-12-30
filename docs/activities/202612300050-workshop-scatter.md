# The engine plants the models received in the game

Step 1 of [three views](../PLAN-VIEW-LEVELS.md): the engine scatters workshop models without a view.

- `WorldWorkshopScatter.Plant` reads count, sizes and depth, plants the copies and gives their ids, shape and reach.
- Copies raised on purpose (negative depth) keep their height, as before.
- The 3D scene only draws the result; its own planting method was removed. No behaviour change is intended.
- `WorldWorkshopScatterChecks` covers defaults, requested values, raised copies and an unknown model.

Not compiled when this record was written.
