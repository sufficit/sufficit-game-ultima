# Lantern interaction

## Investigation

The action button used the common interaction path for NPC dialogue and
scenery inspection. Lanterns already saved the switch and sensor radius
as separate model parameters.

## Changes

The action targets the nearest visible lantern within two horizontal metres
and two vertical metres of the avatar. The existing hint identifies the
switch action. The API checks the session, target asset and authoritative
horizontal position, with half a metre of allowance for pose latency.
The switch flips atomically in the placement journal and propagates through
the existing world edit event. Its sensor radius and other settings are preserved.

## Validation and delivery

- Release publish, RulesSmoke, 28 JavaScript tests and seven server integration
  scenarios passed. Selection tests cover nearer, higher, out-of-range, disabled
  and removed objects. The server tests cover reach, session, target type and
  two successive toggles with the original sensor configuration preserved.
- Chromium exercised the keyboard and touch action paths on published Pages
  build `cb0af10`, both with a worker and on the main thread. It verified
  off and on in the renderer and in the isolated server's saved placement.
  [Pages delivery](https://github.com/sufficit/sufficit-game-ultima/actions/runs/46333048856)
- Run release `59a14c37486146b3af47262c6f28c08e57c520abc5c7e4cc20ec90c2d725ad48` passed the health check, and the public API returned
  HTTP 409 for a distant switch attempt. The production check made no edit
  to a shared lantern.
