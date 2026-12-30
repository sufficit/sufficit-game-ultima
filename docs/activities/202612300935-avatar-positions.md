# The engine tells the lanterns where everyone stands

Step 1 of [three views](../PLAN-VIEW-LEVELS.md): the lantern rule no longer reads positions back from the 3D nodes.

- `PlayerSession.AvatarPositions` lists this player first, then the others, and reuses its array between frames.
- Positions keep full precision; the nodes held them as single precision. Someone who has just joined counts at the
  free place the engine found, which may differ from the waiting place until the next frame.
- `PlayerRemotesChecks` gains 2 checks.

No other behaviour change is intended. Not compiled when this record was written.
