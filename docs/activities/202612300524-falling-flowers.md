# The engine moves the falling flowers

Step 1 of [three views](../PLAN-VIEW-LEVELS.md): the 3D scene no longer decides how ipe flowers fall.

- `WorldFallingFlowers` sheds the flowers, drifts them with the wind, rests them on ground or water and fades them.
- The scene still finds the trees, passes the wind and ground, and draws only the flowers that changed.
- `WorldFallingFlowersChecks` has 8 checks and `GraphicsFallingFlowerChecks` has 2. No behaviour change is intended.

Not compiled when this record was written.
