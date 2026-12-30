# The engine lists the other players

Step 1 of [three views](../PLAN-VIEW-LEVELS.md): the 3D scene no longer decides who is in the room.

- `WorldRemoteUpdate` reads what the live session tells about another player.
- `PlayerSession.JoinRemote`, `MoveRemote` and `LeaveRemote` keep the list, the serials and the waiting places.
- `ResetRemotes` empties the list when a scene starts, because the session outlives scenes.
- The scene creates, moves and removes the bodies and labels.
- `PlayerRemotesChecks` adds nine checks. No behaviour change is intended.

Not compiled when this record was written.
