# The engine says how high conversations are drawn

Step 1 of [three views](../PLAN-VIEW-LEVELS.md): the 3D scene no longer decides the height of the line and title between two characters.

- `WorldCastExchange` gives the height of the line and of the title, beside the reading distance it already had.
- The scene still draws both and turns the title to the camera.
- `WorldCastRosterChecks` adds 1 check. No behaviour change is intended.

Not compiled when this record was written.
