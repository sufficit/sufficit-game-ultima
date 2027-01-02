# The engine keeps the earth of uprooted plants drawn

Step 1 of [three views](../PLAN-VIEW-LEVELS.md): the 3D scene no longer keeps the bare soil and the clods it drew.

- `WorldRootSoilLayer` keeps what the view drew for each plant and decides which to draw, resize, move or drop.
- The scene only draws, places and removes them. Another view can use the same layer.
- No behaviour change is intended. 8 new checks.

Not compiled or seen in a browser when this record was written.
