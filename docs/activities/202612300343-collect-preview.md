# The engine decides what the pointer marks for collection

Step 1 of [three views](../PLAN-VIEW-LEVELS.md): the 3D scene no longer decides what glows under the pointer.

- `PlayerSession.Previews` tells whether anything may be marked: only in collect mode, with the player free.
- `PlayerSession.Collectable` tells whether a click at a point would be accepted, by the rule that refuses it.
- The scene still finds what is under the pointer and draws the glow or the ring.
- `PlayerCollectChecks` gains 3 checks. No behaviour change is intended.

Not compiled when this record was written.
