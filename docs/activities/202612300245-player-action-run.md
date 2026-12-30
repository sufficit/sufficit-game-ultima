# The engine plays the player's action

Step 1 of [three views](../PLAN-VIEW-LEVELS.md): the 3D scene no longer keeps the time of digging and gathering.

- `PlayerActionRun` holds the clip, its time and the point reached for, one per `PlayerSession`.
- It returns the markers crossed in each frame and ends the action with the clip.
- Setting the player up for a new scene ends the action, because the session outlives the scene.
- The scene reads the pose and sends the markers to the page.
- `PlayerActionRunChecks` adds eight checks. No behaviour change is intended.

Not compiled when this record was written.
