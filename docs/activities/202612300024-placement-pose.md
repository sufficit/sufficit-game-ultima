# Placed objects are positioned in the engine, not in the 3D scene

Step 1 of [three views](../PLAN-VIEW-LEVELS.md): the engine reads where an object of the map stands.

- `WorldPlacementPose.Read` turns the server's placement into position, turn, size and tint, for models and lanterns.
- The 3D scene builds its nodes from that pose. No behaviour change is intended.
- `WorldPlacementPoseChecks` covers the ground, own heights, own settings, lanterns and values that are not numbers.

Still in the scene: the order and replacement of placed objects, and the workshop's scatters. Not compiled when this
record was written.
