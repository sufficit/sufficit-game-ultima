# The engine lays each boot print on the ground

Step 1 of [three views](../PLAN-VIEW-LEVELS.md): where a print lies no longer depends on the 3D scene.

- `WorldFootprintPose.Sole` finds the point where a shoe touches the ground and where it heads.
- `WorldFootprintPose.Place` lays the print over its four corners, on level ground or a slope.
- The formulas are the same. The corners no longer reserve memory at each step.
- `WorldFootprintPoseChecks` adds 8 checks.

No behaviour change is intended. Not compiled when this record was written.
