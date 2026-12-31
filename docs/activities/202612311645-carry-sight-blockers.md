# The engine says which objects stand in the way of a lift

Step 1 of [three views](../PLAN-VIEW-LEVELS.md): the 3D scene no longer decides which objects can block the line between
the player's eyes and the object to lift.

- `WorldCarryChoice.Blocks` answers for a scattered copy (it has a collision shape) or a placed object (its asset blocks).
- The scene still casts the ray and says which object it meets.
- `WorldCarryChoiceChecks` adds 2 checks. No behaviour change is intended.

Not compiled when this record was written.
