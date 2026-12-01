# Walking hips vault over the stance leg

Date: 2026-11-30. Follows the
[player motion and clothing review](202611302200-player-motion-and-clothing-review.md),
finding 1 and 2: the stance leg bent to about 45° on every step because the
rendered hips were held on a low, level line.

## Investigation

`PlayerSkinHeight` placed the dressed avatar's hips 6 cm below the standing
support while walking and smoothed them at a rate that removed any rise over
the stance leg. `skin-feet` required a head range under 2.5 cm, which kept
that path in place.

Two approaches were measured on a local build with the
[motion review tools](../../tools/motion-review/bones.mjs):

1. Following the highest hip position both legs can reach. The stance knee
   straightened, but a foot target that moves within one frame on a slope
   pulled the hips down with it: 11 frames in 3 s moved the pelvis more than
   15 mm, up to 36 mm. Rejected.
2. Following the drop of two straight legs computed from the spread between
   the ankle targets, which changes smoothly through the stride. One frame in
   3 s exceeded 15 mm (17 mm). Kept.

## Changes

- `PlayerSkinHeight.Advance` takes a vault weight and the drop for the
  current ankle spread. With the vault, the hips sit 0.8 cm below the
  standing support over the stance foot and sink by 1.1 times the geometric
  drop between steps, bounded at 9 cm. The reach clamp is unchanged, so the
  ankles still meet their targets.
- The vault applies to the natural gait of the dressed avatar and fades from
  the walking pace to the running pace (`PlayerSkinHeight.VaultWeight`).
  Running keeps the level path: a running body is lowest over the stance
  foot.
- `PlayerSkinLegs` exposes the leg length and the ankle target spread.
- `skin-feet` now requires the head to move between 3.0 and 9.5 cm across
  the level trail instead of less than 2.5 cm.
- RulesSmoke checks the geometric drop, the rise and fall of the vaulting
  hips, the level path without the vault, the reach bound and the pace fade.

## Validation and delivery

Rendered skeleton, walk at 1.75 m/s, same route before and after
([before](../figures/motion-review/walk-side.jpg),
[after](../figures/motion-review/walk-side-vault.jpg)):

| Measure | Before | After |
| --- | --- | --- |
| Knee flexion at midstance | 44 to 46° | 22 to 27° |
| Hip-to-ankle length at midstance (maximum 86.6 cm) | 80 cm | 84 to 85 cm |
| Pelvis vertical range, slope removed | 3.2 cm | 8.5 cm |
| Frames in 3 s with the pelvis moving over 15 mm | 0 | 1 (17 mm) |
| Run, knee flexion at midstance | 48 to 66° | 48 to 66° (unchanged) |

- RulesSmoke and the JavaScript unit tests pass.
- `skin-feet` against the local build: main-thread mode passed; worker mode
  passed 5 of 7 runs. The two failures were in gates this change does not
  touch (ankle clearance and pitch; wrist lag at 0.0986 against 0.10), on the
  tall custom profile. The unchanged scenario against production failed the
  same ankle gate in 1 of 3 runs, so that gate was already intermittent.
  Ankle tracking error stayed near 1e-6 m. Head range: 4.7 to 5.9 cm on the
  default body, 7.0 to 7.6 cm on the 1.90 m profile.
- `collision` (contacts, gait, remote avatars) passed against the local
  build in worker mode.

Limitations:

- The vertical range is now about twice an ordinary walk (4 to 5 cm). The
  ankle targets spread about 70 cm with both ankles near the ground; a person
  has the rear heel raised at that moment, which shortens the drop. Raising
  the rear ankle at toe-off is the next step, and should bring the range and
  the remaining knee flexion down together.
- Measured on one route with a slight slope and on the default and tall
  profiles. Stairs, steep slopes, crouching and remote avatars were not
  measured.
- The intermittent `skin-feet` gates were not investigated.
- A person still has to judge the feel.
