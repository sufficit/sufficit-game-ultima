# A jump press waits for the touchdown, and the engine's frame step reserves no memory

## Context

The gamedev skills of gamedev-skills/awesome-gamedev-agent-skills (commit `c6ca6c4`) were read
against the engine on 2026-12-21 and each rule was checked in the code.

- `input-systems`: a discrete press that arrives slightly before it is legal is kept for a short
  window of game time and fires when it becomes legal. `PlayerPosture.Jump` returned at once while
  the character was in the air, so a press made in the last frames of a fall was dropped and the
  player had to press again after landing.
- `performance-optimization`: the steady-state frame reserves no memory. On the garbage collected
  runtime every object a frame creates is collected on a later frame, a periodic hitch. Two places
  in the Sufficit.Graphics scene step created an array per frame:
  `BrowserExports.WorldEditState()`, called by the movement and the camera traces, and
  `GraphicsGameScene.AvatarPositions()`, called by the lantern rule.

The other rules were already met and are not changed: camera smoothing by `1 - exp(-rate * dt)`
with clamped pitch and a hard repositioning after a teleport (`camera-systems`); the radial
stick deadzone, press edges and the device in use (`input-systems`); the world journal written to
a temporary file and moved into place (`save-systems`); remote avatars that follow a target with a
stuck recovery and a scheduler with an anti-flooding budget (`game-ai`); dialogue topics with
stable ids (`dialogue-systems`).

## Decision

- A jump press made in the air is kept for `PlayerPosture.JumpBufferTime` (0.12 s) of the posture's
  own time. If the feet touch the ground inside that window the press becomes the next jump's
  request, and the standing jump's rules apply to it: standing target, headroom, not crouched.
  After the window it expires. Clearing the controls (`CancelJumpInput`) drops it with the other
  jump state.
- `RulesSmoke` counts the bytes the engine's frame step reserves (`EngineFrameBudgetChecks`: input,
  movement, posture, remote avatars and camera for ten simulated seconds) and fails on any. It
  counts; it does not time, so a loaded machine cannot change the result.
- State a frame reads is exposed without creating it: `BrowserExports.WorldHasTunnels()` returns the
  tunnel flag, and `AvatarPositions()` reuses one array and resizes it only when a player joins or
  leaves. `WorldEditState()` stays for the browser page, which reads it when the world changes.

[Rules](../engine/Ultima.Simulation/PlayerPosture.cs) · [Check](../tests/RulesSmoke/EngineFrameBudgetChecks.cs)

## Consequences

- A press just before landing no longer has to be repeated. A press earlier in a long fall still
  expires, so it does not fire a jump the player no longer wants.
- A buffered press jumps from the ground, not from the air: it takes the 0.10 s leg load of any
  standing jump.
- Not added here: coyote time (a jump still allowed for a few frames after walking off a ledge). There
  the character walks into a fall, and allowing the jump would change how ledges behave. That was a
  play decision for the maintainer, not an audit finding. Taken the same day in
  [the ledge jump decision](ledge-jump.md), which leaves this buffer unchanged.
- The count covers the engine's step as `RulesSmoke` drives it. The scene's own step
  (`GraphicsGameScene`) is not part of that project and is not counted: its two per-frame arrays
  were found by reading the code. The check says nothing about GPU time.
- Not verified here: the feel of the buffered jump and frame time on a real GPU. The container
  that made the change has none; the maintainer judges both.
