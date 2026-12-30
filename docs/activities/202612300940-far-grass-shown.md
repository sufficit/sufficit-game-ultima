# The engine says which tiles of far grass show

Step 1 of [three views](../PLAN-VIEW-LEVELS.md): the 3D scene no longer knows where the far blades start to grow.

- `WorldCoverRing.ShowsFar` takes how far the near and the far grass go, and holds the share of the near range (0.64)
  that the scene used to pass in twice.
- `WorldCoverRingChecks` gains 2 checks.

No behaviour change is intended. Not compiled when this record was written.
