# The engine keeps the rock roofs drawn

Step 1 of [three views](../PLAN-VIEW-LEVELS.md): the 3D scene no longer keeps the roofs over closed excavations.

- `WorldCarveRoofLayer` says which roofs to draw, show, hide and remove.
- A change of the ground used to redraw every roof. Now only new or changed roofs are drawn; the gain was not measured.
- The scene only draws, shows, hides and removes them. No change in looks is intended. 6 new checks.

Not compiled or seen in a browser when this record was written.
