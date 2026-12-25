# A jump is still allowed for a short time after walking off a ledge

## Context

The [jump press buffer decision](jump-buffer-and-frame-budget.md) left this open as a play decision: the
character walked into a fall and a press made after the edge did nothing until the touchdown. On
2026-12-21 the maintainer reviewed the proposal (a 0.10 s window) and chose to add it.

## Decision

- When the support leaves the feet, other than by a jump, the standing character keeps
  `PlayerPosture.CoyoteTime` (0.10 s) in which a jump press still starts a jump. The window counts the
  posture's own time and includes its last frame: a frame that starts no later than 0.10 s after the
  ledge counts, so a press made up to 0.10 s late jumps at any frame rate (15 frames at 144 Hz, 13 at
  120 Hz, 7 at 60 Hz, 6 at 50 Hz and 4 at 30 Hz).
- The jump launches at once from wherever the fall has taken the feet, without the 0.10 s leg load:
  there is nothing left to load against, and the load would spend the window falling. Its height above
  the launch point is that of the tap jump. A jump whose legs were already loading when the edge came
  takes off from the edge with the charge it had gathered.
- It is not a second jump. The window opens only when the support leaves the feet, and a launch closes
  it, so a press in the first frames of any jump flight is buffered for the touchdown as before. The
  press buffer (0.12 s) is unchanged: it covers the presses made before landing, the ledge window the
  ones made after an edge.
- The standing jump's other rules hold: standing target, headroom above the feet, and clearing the
  controls (`CancelJumpInput`) closes the window. The approach speed is the ground travel of the last
  grounded step, on level ground (`PlayerMovement.LedgeJumpApproach`): the slope probe would now
  sample the floor below the edge.

[Rules](../engine/Ultima.Simulation/PlayerPosture.cs) · [Check](../tests/RulesSmoke/PlayerLedgeJumpChecks.cs)

## Consequences

- A slip at the edge of a platform, a step or a piece of furniture is recovered by a press made up to
  0.10 s late. Where a late press used to do nothing it now jumps, so ledges are more forgiving. That
  is the intended play change, not a correction.
- The ledge jump starts below the edge by the distance already fallen: about 1 cm after half of the
  window and 5 cm at its end, so its apex is that much below a jump from the edge itself.
- The game clears the controls when a window or a conversation opens, and that closes the ledge
  window: a jump cannot be saved after returning from one.
- Not verified here: the feel on a real device. The checks run the rules without rendering; the
  maintainer judges the feel in the published game.
