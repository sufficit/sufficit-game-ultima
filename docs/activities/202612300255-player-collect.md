# The engine decides a collection click

Step 1 of [three views](../PLAN-VIEW-LEVELS.md): the 3D scene no longer decides what the player can collect.

- `PlayerSession.Reaches` measures the reach, used by the click and by the preview under the pointer.
- `PlayerSession.Collect` refuses with a message, ignores the click or starts digging or gathering.
- The scene finds the object under the pointer and tells the page the answer.
- `PlayerCollectChecks` adds eight checks. No behaviour change is intended.

Not compiled when this record was written.
