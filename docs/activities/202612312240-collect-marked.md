# The engine decides what the pointer marks

Step 1 of [three views](../PLAN-VIEW-LEVELS.md): the 3D scene no longer chooses between marking an object, the soil or nothing.

- `WorldCollectPreview.Of` uses the same answer and refusal as the click, and gives the ring its place and radius.
- The scene still casts the ray, copies the object in the glow material and draws the ring.
- An object that left the map but is still drawn now gets the ring, as the click already digs there.
- 3 checks: a reachable object, reachable soil, and what a click would refuse.

Not compiled when this record was written.
