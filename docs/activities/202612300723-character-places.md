# The engine places the characters that block the player

Step 1 of [three views](../PLAN-VIEW-LEVELS.md): the 3D scene no longer decides which characters stand in the way.

- `PlayerSession.PlaceCharacters` stands the player, the guide and the companion on the ground for the collisions.
- It leaves out the characters the current situation does not have.
- The scene still moves the drawn bodies.
- `PlayerCharacterPlacesChecks` adds 6 checks. No behaviour change is intended.

Not compiled when this record was written.
