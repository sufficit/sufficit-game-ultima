# Player motion and clothing review

Date: 2026-11-30. Build reviewed: `99a5787` on GitHub Pages, main-thread
renderer, WebGL on the desktop's integrated GPU (ANGLE over Vulkan).

## Investigation

The maintainer described the character's movement as very poor and asked for
a recorded diagnosis of movement and clothes.

Method. A probe camera follows the player from a fixed world direction (side,
front, three-quarter) while the simulation runs on a fixed 1/60 s step. Frames
are taken every second simulated frame, so the footage is in simulated time
whatever the host speed. A second pass samples the bones of the rendered
skeleton ("Avery | anatomical body.rig", 53 bones), not the rig nodes.
[Capture tools](../../tools/motion-review/capture.mjs) ·
[bone sampler](../../tools/motion-review/bones.mjs) ·
[gait analysis](../../tools/motion-review/gait.mjs)

Figures (tiles are 1/15 s apart in the walk, 1/30 s in the run, 1/10 s in the
jump): [walk, side](../figures/motion-review/walk-side.jpg) ·
[walk, front](../figures/motion-review/walk-front.jpg) ·
[run, side](../figures/motion-review/run-side.jpg) ·
[jump, side](../figures/motion-review/jump-side.jpg)

### Movement findings

Numbers come from the rendered skeleton and do not depend on the root node.
The reference column is ordinary adult gait from the biomechanics literature,
quoted as ranges, not a measurement made here.

| Measure | Walk 1.75 m/s | Run 4.15 m/s | Reference |
| --- | --- | --- | --- |
| Knee flexion at foot strike | 2 to 14° | 2 to 37° | about 5° (walk) |
| Knee flexion at midstance | 44 to 46° | 48 to 66° | 5 to 20° (walk), 35 to 45° (run) |
| Hip-to-ankle length, midstance vs maximum | 80 vs 87 cm | 73 to 79 vs 87 cm | leg nearly full length at walk midstance |
| Stance share of the cycle | 60 % | 60 % | about 60 % (walk), under 40 % (run) |
| Arm swing about vertical | -4 to +27° | -26 to +73° | roughly symmetric, about ±20° (walk) |
| Shoulder yaw / hip yaw | ±7° / ±2° | ±7° / ±6° | counter-rotating, a few degrees each |
| Step width (ankle to ankle) | 18 cm, constant | 18 cm, constant | 8 to 10 cm, varying |

1. **The stance leg collapses on every step.** The leg lands straight, bends
   to about 45° as the body passes over it and straightens again. A person
   passes over a nearly straight leg, with the pelvis at its highest point.
   This is the "sitting" look in the side figure, tiles 3 and 4 of each row.
2. **The cause is a flat pelvis path, and the tests ask for it.** The pelvis
   and head move only 3.2 cm vertically in the walk (after removing the
   slope). With the pelvis held low and level and a 64 cm step, the leg has
   to shorten by 7 cm at midstance. `skin-feet` requires a head range under
   2.5 cm, and `PlayerSwingEase` exists to smooth the pelvis. Ordinary
   walking at this pace raises and lowers the body by about 4 to 5 cm. The
   gate rewards the crouch.
3. **The run is a fast walk.** The stance share stays at 60 %, so there is
   no flight phase in the leg timing, and the knees bend up to 66° under the
   body. The torso leans 10°, which is right, but it reads as a crouched
   shuffle.
4. **The arms stay in front of the body.** In the walk they swing from 4°
   behind to 27° ahead and never pass behind the hip. In the run the arm
   reaches 73° forward with an open hand. In the jump both arms stay
   stretched forward from takeoff to landing.
5. **The upper body is one rigid block.** Torso lean varies by less than 1°
   through the cycle, the hips barely counter-rotate in the walk (±2°), the
   feet stay on two parallel rails 18 cm apart, and from the front nothing
   shifts over the supporting leg.
6. **The root node is not a body reference.** `player` moves 11 cm
   vertically within the walk cycle (detrended), while the pelvis moves 3 cm.
   Heights measured relative to the root look like a 9 cm bob that does not
   exist. Measure the rendered bones in world space.

### Clothing findings

Seen in the same footage, on the default shirt and on `?outfit=hoodie`.

1. A dark ring floats around the neck, separated from the shirt, in every
   pose and from every angle.
2. The shirt hem flares outward at the waist like a short skirt and keeps
   that shape while standing, walking and jumping.
3. A thin dark line sticks out behind the neck and shoulder in the side
   views of the run and the jump.
4. The trousers read as one baggy volume: no knee or thigh definition, and
   in dark colours the legs disappear, which hides the gait.
5. `?outfit=hoodie` shows a long-sleeved top with no visible hood. (Wrong: seen only from the
   front. The lowered hood rests on the upper back; see the scarf and hem record.)
6. Shirt and trouser colours change between sessions; the head is bald and
   the face has no visible features at play distance.

## Changes

None to the game. This record adds the capture tools and four figures.

## Validation and delivery

- The three captures (side, front, hoodie three-quarter) completed with 630
  frames each on the real GPU. Videos were produced locally and are not in
  the repository.
- A first reading of the bone data used the root node as the height
  reference and overstated the vertical bob. It was corrected before this
  record; finding 6 keeps the lesson.

Limitations: one avatar, level-ish garden ground with a slight slope, one
build; turning, reversing and stopping were recorded but not analysed; no
comparison clip was rendered side by side; the reference ranges are from the
literature; a person still has to judge the feel.

## Suggested direction

1. Let the pelvis rise over the stance leg (about 4 to 5 cm at this pace) and
   change the `skin-feet` head gate from "under 2.5 cm" to a band around the
   expected value. This alone should remove the collapse.
2. Give the run a flight phase: stance share under 40 %.
3. Make the arm swing symmetric about the hip line and bend the elbow near
   90° in the run; drop the forward reach in the jump after takeoff.
4. Narrow the step width and add pelvis shift and counter-rotation.
5. Consider driving the base cycle from a captured clip (the CC0 libraries
   already listed in the locomotion skill include walk and run) and keeping
   the procedural layers for foot placement, lean and look.
6. Add gates on what was wrong here: midstance knee flexion, stance share
   per gait, arm swing symmetry, step width.
