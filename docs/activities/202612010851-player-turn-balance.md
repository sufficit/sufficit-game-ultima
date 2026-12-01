# Player balance through turns

## Investigation

The dressed avatar leaned forward and sent both arms toward the ground
during ordinary directional changes. In an unobstructed 90-degree
walking turn, the torso peaked at 21.1 degrees of forward pitch.
Redirecting the swing foot around the planted foot was triggering the
same recovery as a trip. The balance solver also used the lateral
deviation of each foot without adding its stance width.

## Changes

- The natural gait still redirects the swing foot for clearance. This
  planned correction no longer triggers an impact brace.
- The balance solver receives the centers of the two soles, including
  stance width and each sole's orientation. The arm bracing and fall
  response still apply to physical impacts.
- The body leans slightly into the resolved ground path, with a filtered
  roll and a smaller counter-roll of the head. Ordinary foot contact,
  pivots and airborne movement keep their existing paths.

## Validation and delivery

- The comparable 90-degree walking turn measured 2.1 degrees of peak
  forward pitch and 3.8 degrees of inward roll. Diagonal turns, running
  turns, reversals and gradual gamepad turns in both directions stayed
  balanced in the browser trace.
- Release and terrain worker builds, RulesSmoke, 33 JavaScript tests,
  repository tools and the browser suite build passed.
- The collision and gait suite passed in both render paths, including
  its new checks for pitch, roll, arm bracing and planted-foot drift.
  The explicit balance-impulse scenario still produced a fall, and
  the worker's dressed-avatar poses scenario passed.
- The [Pages release](https://github.com/sufficit/sufficit-game-ultima/actions/runs/46638930915)
  served `bc26abca5229668a4861f71413ddfa42db1ac49e`. The full collision
  and gait suite passed on the public URL in both rendering modes.
