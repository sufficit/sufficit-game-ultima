# The engine reads the copies the players moved

Step 1 of [three views](../PLAN-VIEW-LEVELS.md): the 3D scene no longer reads the server's `relocate` records.

- `WorldRelocation` reads a record: the copy's id, place, turn and the bare soil it left (`WorldRootHollow`).
- `WorldScatters.Record` remembers the place and moves the copy, unless it is in the player's hands.
- The scene still draws the bare soil and the clod of earth.
- `WorldRelocationChecks` adds 6 checks. No behaviour change is intended.

Not compiled when this record was written.
