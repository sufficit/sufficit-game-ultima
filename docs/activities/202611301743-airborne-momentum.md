# Airborne player momentum

## Investigation

The movement solver previously applied ground steering, throttle, braking
and planted pivots in the air. The vertical simulation already ran in C#
and provided the airborne transition for jumps and unsupported drops.

## Changes

- C# retains the last actual horizontal displacement per second on
  takeoff or support loss. In the air the movement solver sweeps using
  that velocity, while body yaw and the crouch pose remain controllable.
  A horizontal obstruction cancels the remaining airborne momentum.
- Ground steering takes over on landing. A jump from rest stays vertical.
  A ground support drop over 0.18 m starts gravity at the previous
  support height. A platform previously used for landing releases the
  character at its edge using the existing support rule.
- The office scenario builds momentum before the jump and tries steering
  across the path during ascent and during the subsequent fall.

## Validation and delivery

- RulesSmoke covers a standing jump, retained speed at two time steps,
  air facing and posture changes, landing, loss of support and a wall
  collision. All 44 JavaScript tests and the Release publishes passed.
- The office browser scenario passed in Chromium WebGL main and worker
  modes. The player kept X at 6.65 while asked to turn sideways during
  the jump and drop, landed on the tabletop and returned to floor level.
- The [Pages deployment](https://github.com/sufficit/sufficit-game-ultima/actions/runs/46507636438)
  served build `90df939`. The live worker passed the jump and drop:
  X stayed at 6.65, the avatar settled at Y 0.424 on the table,
  and it returned to its original floor height after the drop.
