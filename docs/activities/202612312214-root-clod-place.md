# The engine places the clod of an uprooted plant

Step 1 of [three views](../PLAN-VIEW-LEVELS.md): the 3D scene no longer decides which plants carry a clod of earth.

- `WorldCarryItem.Clod` gives its centre in engine axes, its size and whether it shows.
- `WorldScatters.Moved` lists the planted copies the players carried elsewhere.
- The scene only draws the clod. The picture should not change.
- 4 checks: a plant in the ground, an uprooted one, an object without roots, and the list of moved copies.

Not compiled when this record was written.
