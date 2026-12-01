# Toes showing through the boots

Date: 2026-12-01. The maintainer reported that the shoe looked pierced, with a
screenshot of a light spot on the toe of a boot.

## Investigation

Close-ups of the feet showed the bare big toe of the body mesh protruding
through the toe of each boot ([before above, after below](../figures/motion-review/boots-before-after.jpg)).
The complete body stays under the garments, and the bare foot is longer than the
boot at the big toe. The spot is visible in footage from before the gait changes
of 30/11, so they did not cause it.

## Changes

- When the dressed avatar is bound, the body mesh drops every triangle with a
  vertex led by a toe bone (`ball_l`, `ball_r`): 2,740 of 18,000. The boots are
  always worn, so the opening is inside them.
- `outfit-preview` and `outfit-posture` expect 45,780 body indices instead of
  54,000.

## Validation and delivery

- JavaScript unit tests pass.
- Against a local build, worker mode: `outfit-preview`, `outfit-posture`,
  `skin-feet` and `poses` passed.
- Checked in close-ups from the front, the side, above and behind, standing.

Limitations: checked standing on the default body and outfit; not checked
crouching, kneeling or lying, where the boot bends. If an outfit without boots
is added, the toes have to be kept for it.

## Follow-up: skin under the trousers

The limitation above was checked on the published build: crouching, sitting and
lying. Sitting showed the same defect elsewhere: patches of skin through both
trouser knees and a bare foot at the cuff
([before above, after below](../figures/motion-review/sit-skin-before-after.jpg)).

`hideToes` became `hideCoveredSkin`: besides every triangle on a toe bone, the
body drops the triangles wholly led by the thigh, calf and foot bones (5,964 in
all; 36,108 indices remain). Triangles shared with the pelvis stay, so the waist
is closed when the shirt rides up. `outfit-preview`, `outfit-posture`,
`skin-feet` and `poses` passed against a local build.

Seen and not changed: in the sitting pose the boots reach below the ground
(their bounds go 19 cm under the player root), so no boot shows at the cuffs.
That belongs to the pose, not to the garments.

