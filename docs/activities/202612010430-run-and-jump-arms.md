# Arms in the run and in the jump

Date: 2026-12-01. Follows finding 4 of the
[player motion and clothing review](202611302200-player-motion-and-clothing-review.md).

## Investigation

- Run: the elbow bent 0.83 rad at full pace and the swing was centred on the
  shoulder, so the hand reached to chest height with a nearly straight arm.
- Jump: the airborne arm target stayed forward of the body for the whole
  flight (-1.2 rad rising, -0.35 at the apex, -0.55 falling).
- Walk: the review called the walking arms a defect because the shoulder-to-hand
  line swings from 4° behind to 27° ahead. That measure includes the bent
  elbow, which carries the hand forward, and the walking arms come from the
  authored clip. No change was made to the walk; the finding was overstated.

## Changes

- Run: the elbow bends 1.33 rad at full pace (`PlayerGaitPose`), and the swing
  is centred 0.35 rad behind the shoulder (`RunArmBias`), fading in with the
  running share of the pace.
- Jump: the arms rise with the ascent (up to -1.25 rad, following the square
  root of the rising speed), return to the sides at the apex and trail 0.15 rad
  behind in the fall. RulesSmoke checks that they are back at the sides before
  the landing.

## Validation and delivery

Rendered skeleton, run at 4.15 m/s on a local build:

| Measure | Before | After |
| --- | --- | --- |
| Shoulder-to-hand distance (shorter is a more bent elbow) | 41.5 to 47.2 cm | 32.7 to 40.6 cm |
| Shoulder-to-hand line about vertical | -26 to +73° | -31 to +68° |

[Jump after the change](../figures/motion-review/jump-side-arms.jpg): arms forward
at takeoff, down by the apex, at the sides on landing.

- RulesSmoke and the JavaScript unit tests pass.
- Against the local build, worker mode: `poses`, `skin-feet`, `step` and
  `collision` passed.

Limitations: the hands stay open in the run; the run still has no flight phase
and the same 18 cm step width; a person still has to judge the feel.
