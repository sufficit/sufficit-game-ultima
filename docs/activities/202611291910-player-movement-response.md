# Player movement response

## Investigation

The maintainer asked for better character movement and approved four
candidates found in `PlayerMovement`:

- A reversal beyond about 126° stopped the character for a 0.42 s planted
  pivot.
- The travel heading followed the input at once. Translation was then scaled
  by cos⁴ of the angle between heading and body, so a 45° change kept 25% of
  the step and a quarter turn stalled until the body caught up.
- A stick walked at any deflection up to 92% and ran above it, with no pace
  between 1.38 m/s and 4.15 m/s on the dressed avatar.
- The dressed avatar walks at 1.50 m/s. Its ground-locked stride is about
  1.09 m, so that pace is already about 165 steps per minute.

A skills article supplied by the maintainer was reviewed first. It covers
Unity, Unreal, Godot, Three.js and Blender, and gives no character controller
guidance beyond frame-rate-independent movement, which the game already has.
No skill from it was installed.

## Changes

- The travel heading now steers toward the input through an arc while the
  character is moving: 12 rad/s at walking pace, easing to 8 rad/s at running
  pace. Below 0.4 m/s, during a pivot and in the aimed close view the heading
  still follows the input at once.
- The turn penalty is cos² of the heading error. Steering keeps that error
  small, so the penalty now applies mainly to the first stride after a
  standing turn.
- The planted pivot takes 0.32 s. Its foot sequence is driven by progress and
  is unchanged.
- Stick deflection selects the pace continuously. It scales the walking pace
  linearly, blends toward running from 70% deflection and reaches the running
  pace at 98%. Shift still runs at the stick or key magnitude.
- The keyboard walking pace stays at 1.50 m/s. Raising it without a longer
  stride would push the cadence toward a run, and the stride is calibrated
  against the authored walk and the foot contact solve.
- The player guide lists how to run with a controller and on touch.

## Validation and delivery

- `dotnet run --project tests/RulesSmoke -c Release` passed. New checks in
  `PlayerMovementChecks` cover the walking quarter turn (arc within the steer
  rate, pace above 90% of cruise, no pivot), the standing start, the pivot
  duration and the stick pace curve. The existing pivot, collision and aimed
  backpedal checks passed unchanged apart from the cos² expectation.
- `node --test tests/*.test.mjs` passed.
- A local Release publish with the rebuilt terrain WebAssembly passed the
  Chromium scenarios `input-devices`, `camera-views`, `step`, `balance`,
  `office-table-jump`, `office-plant` and `skin-feet` in worker mode.
- Delivered in commit `db62ec3`. The
  [Pages deployment](https://github.com/sufficit/sufficit-game-ultima/actions/runs/46316368998)
  succeeded and the live `build.json` reported that commit. `input-devices`
  and `step` passed against the live build.
- `camera-views` fails on the deployed artifact at "Scroll out reaches the
  expanded limit in clear space" in the garden, in both render modes. The
  artifact of the preceding commit `8c5cb1f` fails at the same check when
  served locally, so the failure predates this change. The scenario passed on
  the local publish, which uses locally prepared assets.
- Limitations: the `collision` scenario, which contains the gait metrics,
  timed out at "mundo carregado" on both the local build and the production
  build that predates this change, so it gave no evidence either way.
  `skin-feet` failed once locally and once on that production build at the
  wrist-lag threshold (0.0998 against 0.10) and passed on rerun. The feel of
  the new response was not judged by a person in this delivery.
