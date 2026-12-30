# The engine walks the companion

Step 1 of [three views](../PLAN-VIEW-LEVELS.md): the 3D scene no longer keeps where the wandering companion is.

- `WorldCompanion` holds its place, height and heading, and decides whether it patrols or listens to the player.
- The scene still poses and draws the body and reports the height of the drawn feet.
- `WorldCompanionChecks` has 8 checks. No behaviour change is intended.

Not compiled when this record was written.
