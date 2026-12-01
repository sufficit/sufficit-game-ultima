# First step from rest

Date: 2026-12-01. The maintainer found the walk good after the
[hip vault](202611302330-walking-hip-vault.md) and
[heel-off](202612010030-heel-off.md), and reported a strange forward lean when
the character starts to walk.

## Investigation

Measured on the rendered skeleton with a fixed 1/60 s step, starting from rest:

- The trunk does not lean at the start. The head stays 3 to 4° ahead of the
  pelvis standing, starting and walking, and the rig's torso pitch stays at 0.
- The speed reaches 1.75 m/s in 0.2 s.
- The gait resumed from the phase left by the last stop. On the measured
  start, one foot was near the end of a swing: it travelled 20 cm forward in
  four frames while lifting 1 cm, and the hips dropped 1.5 cm in one frame as
  it landed. Whether a start looked like this depended on where the previous
  walk had stopped.

That fast shuffle with the sudden drop is the most likely source of the
reported lean; the footage shows the body lunging onto the front foot.
[Before](../figures/motion-review/start-before.jpg)

Two other attempts were measured and dropped:

- Shorter first steps (60 % of the stride, growing back at 3 per second)
  smoothed the start but moved every scripted scenario to another point of the
  stride: the reversal pivot and the step over the log left their limits.
- Starting with one foot at the very beginning of its stance kept that foot
  planted for a whole stance from under the body. It trailed 57 cm and the hips
  dropped 14 cm.

## Changes

- A start from rest in the natural gait sets the gait phase so that one foot is
  40 % into its stance and the other 40 % into its swing
  (`PlayerFootContacts.StartPhase`). The planted foot then trails about as far
  as in a steady stride, and the other makes a full-height first step. Of the
  two mirrored phases, the one nearer to the phase left by the last stop is
  used, so the lead foot still varies. Pivots and aimed movement are unchanged.

## Validation and delivery

Start from rest on a local build, same route
([after](../figures/motion-review/start-first-step.jpg)):

| Measure | Before | After |
| --- | --- | --- |
| First swing: forward travel / frames / peak lift | 20 cm / 4 / 1.0 cm | 28 cm / 12 / 4.8 cm |
| Largest hip drop in one frame during the first half second | 1.5 cm | 0.6 cm |
| Hip height at the first and second dips | -3.3 and -5.6 cm | -5.1 and -5.5 cm |

- RulesSmoke and the JavaScript unit tests pass.
- Against the local build: `skin-feet` passed in worker and main-thread mode;
  `step` and `poses` passed; the gait and remote parts of `collision` passed
  when run without the contact part, which fails on the unchanged main as
  recorded in the heel-off activity.

Limitations:

- The trunk lean itself was not found, so this fixes the start that was
  measured, which may or may not be everything the maintainer saw.
- The first dip is now as deep as a steady stride (about 5 cm). It is gradual,
  but the body still reaches full pace and full stride within 0.2 s.
- Measured on level-ish ground with the default body, after a stop of more
  than a second. Starts on slopes, after a turn in place or while aiming were
  not measured.
