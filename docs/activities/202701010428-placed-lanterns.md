# The engine says which placed objects are lanterns

Step 1 of [three views](../PLAN-VIEW-LEVELS.md): the 3D scene no longer reads lantern settings from the server's map.

- `WorldLantern.Of` reads a placement and gives its lantern, or nothing when the object gives no light.
- It also gives the post, the colour and how high the light hangs, for garden and stone lanterns alike.
- The light itself, its colour and its height do not change.
- 5 new checks.

Not compiled or seen in a browser when this record was written.
