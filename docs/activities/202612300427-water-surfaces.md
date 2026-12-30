# The engine holds the painted water

Step 1 of [three views](../PLAN-VIEW-LEVELS.md): the 3D scene no longer decides which waters exist or how they stand.

- `WorldWaters` reads the water paints still in the world: size, height above the ground and current.
- It also answers where falling flowers rest: on the highest water over a point, or on the ground.
- The scene still draws the discs, scrolls the ripples and finds the water under the pointer.
- `WorldWatersChecks` adds 11 checks. No behaviour change is intended.

Not compiled when this record was written.
