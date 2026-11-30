# Guardian tool receipts

## Investigation

Guardian local inference already performed a bounded follow-up after inspecting
the scene. It passed the scene as raw context. Confirmed property edits had a
server receipt, but their reply omitted the actual parameter value, and a
repeated relative edit could apply twice at the API boundary.

## Changes

Vendored the public Harness 0.9.0 package. A scene inspection now returns a
correlated result through the existing inference adapter. On confirmation, the
browser submits the proposal turn ID as the operation ID. The server compares
requests under the world lock and returns the original successful receipt for
identical retries. Numeric and color replies use the confirmed values. A
rejected edit explains the rejection, and a confirmed plan uses the same
replay mechanism as a property edit.

The server keeps the latest 256 successful receipts per running world, scoped
to the authenticated game session. The receipt window ends with eviction,
session expiry or a server restart.

## Validation and delivery

- Release WebAssembly publish, RulesSmoke, 41 JavaScript checks and all seven
  server integration scenarios passed. The garden integration verified actual
  lamp state and revision for completion, rejection, identical replay,
  changed-payload conflict and confirmed batch replay.
- [Published game](https://sufficit.github.io/sufficit-game-ultima/) served
  build `c3bc658d047585e25e699a93579f60c8f8ee34f9`.
  [Pages deployment](https://github.com/sufficit/sufficit-game-ultima/actions/runs/46475738681)
- Run backend release `c27a47429a4a95f9b4658696b6b4913d4142d1aefe2f4e201c69381f5d367338` kept the existing world volume and reported
  the new capability on both endpoints. The read-only session inspected the
  garden and left world revision 85, 23 placements and 34 edits unchanged.
  Mutation and replay were tested against the isolated integration server.
- [Harness release](https://github.com/sufficit/sufficit-ai-harness/releases/tag/v0.9.0)
