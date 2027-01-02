# The engine keeps the placed objects drawn

Step 1 of [three views](../PLAN-VIEW-LEVELS.md): the 3D scene no longer keeps the list of objects placed on the map.

- `WorldPlacementLayer` keeps what the view drew for each object and decides which to stand, hide, rest on the ground, swim or drop.
- The scene draws them and does what it is told. Another view can use the same layer.
- An object drawn twice now drops its former drawing. No other behaviour change is intended. 6 new checks.

Not compiled or seen in a browser when this record was written.
