# The engine applies the collected resources

Step 1 of [three views](../PLAN-VIEW-LEVELS.md): the 3D scene no longer reads what the world already gave.

- `WorldCollected` remembers the ids, digs the pits of collected soil and tells which ground to paint again.
- The scene still hides the objects and repaints the ground.
- `WorldCollectedChecks` adds 6 checks. No behaviour change is intended.

Not compiled when this record was written.
