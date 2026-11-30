# Camera-prioritized vegetation work

## Investigation

Grass tiles kept distance order in every direction. Canopy wind was sampled
for every enabled instance and its shader bend was updated at up to 30 Hz.
Both ran off camera even when the renderer culled their main draw.

## Changes

A shared padded frustum follows the active camera. Near and lawn tiles in
view take priority, nearby tiles warm up behind the camera, and spare
frames gradually build the background. Far grass keeps its independent
coarse queue. Existing tiles stay cached for turns.

Hidden tree crowns refresh the visual bend at about 4 Hz and sample their
local wind about every 0.8 seconds. The full visual cadence resumes within
the padded view. Timing uses the monotonic frame clock, independently of
the in-game clock. Physics, density and shadow casting keep their rules.

## Validation and delivery

- RulesSmoke, all 46 JavaScript checks and Release publish passed.
- WebGL main and worker runs kept grass present after a 180-degree turn.
  The candidate produced 14/14 and 23/23 first detailed grass tiles inside
  the padded view. The same baseline windows produced 17/20 and 21/23.
- Across comparable 3.5-second windows, canopy bend writes went from
  18,480–21,384 to 8,792–8,872. Wind-field sample points went from
  4,224–4,488 to 2,096–2,280. Draw timings varied across runs and do not
  establish a device-independent FPS gain.
- A stationary-view cache cut repeated classification scans. The final local
  worker measured 0.052 ms of canopy CPU per draw versus 0.051 ms on baseline,
  with 8,712 bend writes versus 21,120 over the same measurement window.
- The [Pages deployment](https://github.com/sufficit/sufficit-game-ultima/actions/runs/46535721869)
  served build `47f2d7b` with both vegetation commits. The live worker
  built its first 30 detailed tiles inside the padded camera view and
  restored detailed grass after a 180-degree turn. It logged no browser
  errors in the probe.
