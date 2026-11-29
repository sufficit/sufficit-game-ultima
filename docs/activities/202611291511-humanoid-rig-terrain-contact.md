# Humanoid rig and terrain contact

## Investigation

The existing humanoid anatomy is the runtime source for joint names, neutral
coordinates and proportions. Use it to rig one reference humanoid, keep motion
and contact solving in C#, and validate the result on the existing game paths.

## Changes

1. Specify the neutral pose, axes and angular limits. Keep stable
   joint IDs and hierarchy. Export primary flexion metadata and verify the
   contract and custom body proportions in RulesSmoke.
2. Author a reference humanoid mesh and armature in Blender. Map it to
   the game IDs, document rest-space transforms, weight the mesh, and export a
   GLB. Check the imported skin, bind pose and deformation at hips, knees and
   ankles before extending to arms and hands.
3. Drive the skin from the C# pose. Map model rest space to the
   imported bone space, keep the current foot contacts and IK, and verify
   equivalent poses in the worker and main-thread renderer. Define when to use
   authored clips and when to apply procedural contact corrections.
   First, prepare and verify an optimized Innerscene human base mesh as the
   maintainer's visual reference. Then exercise the C# pose on that mesh in
   the game before considering it for the default avatar.
   Fit its legs to the final procedural ankle targets with a two-bone solve
   that preserves segment lengths, knee bend direction, and sole rotation.
   Add a coordinated pelvis, chest and arm gait sampled from the existing
   stride phase. Verify whole-body motion and retain the ankle alignment
   checks before publishing the preview.
   Measure vertical bounce on a repeatable route. Tune travel pace and damp
   presentation height against real support while keeping both ankle targets.
   Repeat the measurements and verify the published preview.
   Calibrate the imported arm rest pose against the motion comparison, add
   damped hand follow-through and relaxed finger curl, then re-record the
   profile and verify the published build.
   Reduce the imported finger splay and drive each phalanx with its own
   damped response to the preceding segment. Compare the hand in profile
   and verify the browser regressions before publishing.
4. Validate walking, stopping, a 180° turn, stepping over a low log,
   and walking on a slope with two different body profiles. Measure planted
   foot drift and frame cost against the current rig under the same conditions.
   Check joint motion, mesh deformation, and the live build before delivery.

## Checkpoint 1 evidence

The C# anatomy export preserves all 73 neutral pivots, parent links and motion
types from the joint map. It supplies primary axes and authoring limits to 69
pivots. RulesSmoke verifies the contract and custom proportions. The JavaScript
suite, WASM build and Blazor Release publish passed. The local Chromium test
verified a custom profile and the imported metadata in the Garden and Office
with both renderer modes.
The same Chromium scenario passed on the public Pages build
`a68bcad84ca6d5bbce3524529f4064d9f047de5c` in both renderer modes.
[Pages workflow](https://github.com/sufficit/sufficit-game-ultima/actions/runs/45995042423)

## Checkpoint 2 evidence

The [Blender master and GLB reference](../../assets/characters/README.md) derive
their 74 bones from the C# neutral pose, including the actor root. The closed
lower-body surface blends weights across the hip, knee and ankle. Khronos
validation reported zero errors and warnings. Babylon.js in Chromium verified
the skin, the named hierarchy, rest pivots within 0.05 mm and independent
deformation of those joints. The reference was refined to join the sleeves to
the torso. The isolated Chromium test verified both shoulders after that change.

The playable avatar and Blender reference now share the MPFB2-based default
shoulder pivots. The playable sleeve geometry follows separate external
heights and width from one central ANSUR II profile. The Blender model uses
the same exterior heights at the sleeve opening.
[Measured references](202611270952-humanoid-shoulder-references.md)

## Checkpoint 3 evidence

The [Innerscene preview](../../assets/characters/README.md#innerscene-local-player)
uses 18,000 triangles and 53 bones. The local player can select it with
`?avatar=innerscene`. Main-thread and worker Chromium runs verified that the
body renders and the left knee rotates when the player walks. The preview
carries pose deltas onto the imported rig while C# still drives contacts.
A corrupted download was rejected by SHA-256 and left the procedural player
visible. The default URL made no preview asset request. RulesSmoke, all 16
JavaScript tests, and the Blazor Release publish passed.

The Innerscene preview now passes both leg chains to one C# two-bone solve
after gameplay contacts settle. The solve preserves bone lengths and the
incoming knee plane, lowers the visual pelvis within a 15 cm allowance, and
clamps unreachable targets. Babylon applies the solved joint positions while
keeping the posed sole orientation.

The previous release averaged 11 cm of horizontal ankle error during walking.
The `skin-feet` Chromium scenario passed for the default 1.75 m body and a
1.90 m body with different leg proportions, in both renderer modes. It
checked walking, stopping, a 180-degree reversal and preservation of both
segment lengths. Horizontal error stayed under 1 mm in the sampled frames.
The same scenario passed on Pages build `653ab919cae19390ffaca1c07d079024eb2c8584`
in both modes. [Pages workflow](https://github.com/sufficit/sufficit-game-ultima/actions/runs/46076513787)

The whole-body preview adds coordinated hip and thorax rotations, lateral
weight transfer, clavicle movement and phased elbow and wrist motion. The
C# curves use the existing foot-cycle phase, scale with gait weight and
allow more elbow flexion as pace increases. These animation amplitudes are
artistic tuning values. The biomechanics references describe coordination
and timing across walking speeds.
[Collins, Adamczyk and Kuo](https://pmc.ncbi.nlm.nih.gov/articles/PMC2817299/)
and [Bruijn et al.](https://pubmed.ncbi.nlm.nih.gov/17669652/)

RulesSmoke verified phase relationships and fade to rest. Chromium sampled
both hands alternating fore and aft in actor space, with 36–40 cm of travel
per hand during walking. The same test verified rotation in the pelvis,
thorax, both clavicles and both elbows and retained sub-millimetre ankle
alignment across both profiles and renderers.
The published build `8ac8c38c7ff4df99ee632c7cb31da4f5119cd500` reproduced
those checks with 34–39 cm of hand travel across the four runs. The preceding
build already moved the hands through about 27 cm in the default profile,
but published joint samples showed effectively constant rotations at the
pelvis, thorax, clavicles and elbows.
[Pages workflow](https://github.com/sufficit/sufficit-game-ultima/actions/runs/46081474377)

## Vertical stability and pace

The previous preview inherited the cyclic height of the gameplay leg solve.
It showed 5.7 cm of head-height excursion in a sampled Garden route. The
preview now filters its body height against the support surface, leaves leg
reach in reserve through the stride, and limits the final height to the two
ankle targets. Walking is capped at 1.65 m/s, with a pace-dependent stride,
gentler acceleration and braking, and a shallower swing arc whose vertical
velocity starts and ends at zero.

The local repeat of the route showed about 2 cm of head-height excursion.
On the level subsegment, `skin-feet` showed 0.4–0.5 cm for the default body
and 1.6–1.8 cm for the custom body in the two Chromium renderer modes. All
four runs retained ankle alignment, leg length and arm swing.
The published build `6c47cc641a9c303bc94a9d351d9d2bf5842b3523` also passed
all four runs. Head height varied by at most 3.2 mm for the default body and
16 mm for the custom body in the sampled level subsegment.
[Pages workflow](https://github.com/sufficit/sufficit-game-ultima/actions/runs/46083190557)

The installed [unity-animation](https://github.com/gamedev-skills/awesome-gamedev-agent-skills/tree/c6ca6c41c839b68319ffc08430b99ab768debc32/skills/unity/unity-animation)
and [physics-tuning](https://github.com/gamedev-skills/awesome-gamedev-agent-skills/tree/c6ca6c41c839b68319ffc08430b99ab768debc32/skills/disciplines/physics-tuning)
skills informed speed-driven blending, damping and the choice of one owner
for the final visual height.

## Arm and hand follow-through

A side-view recording of the previous preview measured 46 degrees of elbow
flexion at rest and 50–63 degrees during walking, compared with 2–27 degrees
in UFSC's selected neutral male motion-capture trial. The recorded index,
middle and thumb joints kept one local rotation throughout the old clip.

The preview now corrects the imported forearm rest orientation. Two damped
states per wrist respond to the forearm swing. The fingers use a progressive
resting curl and a small wrist-dependent change. The new local recording
measured about 13 degrees at rest and 17–30 degrees during walking. Both
renderer paths and both body profiles passed wrist, finger and ankle checks.
[Published build `a73b02f`](https://github.com/sufficit/sufficit-game-ultima/actions/runs/46099867470)
passed all four browser runs and supplied the after footage for the comparison.
[UFSC locomotion dataset](https://tecmidia.ufsc.br/en/locomotion-dataset/)

The next pass brought the finger bases toward the middle finger's direction
in the palm plane and increased their resting curl. The torso, shoulder and
elbow pitch feed the damped wrist, and each finger segment follows the previous
one with decreasing amplitude. A unit test verifies the ordered peaks and
settling. Side-view sampling reduced the index-to-pinky distal span from
1.30 to 1.09 times the base span. Both body profiles and both renderer paths
passed the local regression scenario.
All four runs also passed on [published build `52ac4e4`](https://github.com/sufficit/sufficit-game-ultima/actions/runs/46100686392),
which supplied the after footage for the finger comparison.

## Arm carriage and ankle follow-through

An additional mirrored 0.075 radians of shoulder adduction moved each wrist
3.2 cm inward in the default standing profile. During swing, the preview
damps ankle pitch against a toe-down and heel-up target curve, limits rotation
by foot clearance, and resets the swing contribution during support. The
fixed-step check verifies delayed pitch, reversal and a stable planted foot.
Both profiles and renderer paths passed the browser checks for resting wrist
spacing, arm and finger motion, and ankle alignment.
The same four browser runs passed on [published build `2e9b868`](https://github.com/sufficit/sufficit-game-ultima/actions/runs/46101124099).

## Uneven terrain

The terrain fixture uses the normal C# heightfield with a 28 cm sculpted
hill and a 12 cm solid box step. It covers the approach, traversal,
standing stop and 180° return in a 700 × 480 Chromium viewport. The
fixture reads deformed boot vertices and world-space ankles and includes
the procedural avatar for comparison. Each test runs a 1.75 m default
profile and a 1.90 m profile with different leg proportions.

The old center-only obstacle ray allowed the front or rear of the sole
to pass the step edge before obtaining support. The renderer now checks
a rotated footprint for step geometry. C# holds the sole flat on raised
solid support, matches fore-aft pitch to the heightfield and raises the
target to clear the sampled heel and toe. The imported ankle target
includes a 20 mm reference-model correction scaled with stature to
align the baked boots with the gameplay floor. GLB URLs resolve against
the application base, so the default avatar also loads under the
nested environment route.

C# supplies the contact targets during locomotion. An imported clip
can drive upper-body animation between contacts. Any authored foot
motion still needs world-space stance anchors and the leg solve against
the terrain. The heightfield correction covers regular terrain while
volumetric tunnels retain their existing contact solver.

## Validation and delivery

RulesSmoke and all 16 JavaScript tests passed. The Release build passed
the Chromium gait, articulated-step, postures, office and new terrain
scenarios in both WebGL renderers. The solid-step clearance assertion
failed on the center-only probe, which reproduced the regression.

The serial local comparison used SwiftShader. It measures CPU work in the
loop before recording the pose, rather than GPU latency. The procedural
and dressed rigs used their usual travel speeds and the same route.

| Renderer | Profile | Procedural CPU p95 | Dressed CPU p95 |
| --- | --- | --- | --- |
| Main thread | 1.75 m | 1.0 ms | 1.5 ms |
| Main thread | 1.90 m | 0.8 ms | 1.5 ms |
| Worker | 1.75 m | 0.9 ms | 1.2 ms |
| Worker | 1.90 m | 1.1 ms | 1.4 ms |

The [published Pages build](https://github.com/sufficit/sufficit-game-ultima/actions/runs/46293280878)
`2e6280ea92884bca73b7eb4a9404d9e6c139c2d2` passed all eight terrain combinations.
The skinned avatar's minimum measured swing clearance at the step was
26.8 mm, with up to 0.4 mm of sole overlap at the
step top and 22.3 mm on the hill. Maximum measured planted-foot
drift was 20.5 mm. These values describe the fixture and its
sampling cadence.

Run the [terrain scenario](../../tests/WorldCollisionE2E/SkinTerrain.cs)
with `dotnet run --project tests/WorldCollisionE2E -c Release -- skin-terrain`.
Set `ULTIMA_MODE=main` to use the main-thread renderer. The default
scenario targets GitHub Pages and configures the audited route in isolation.

[Kovar, Schreiner and Gleicher's footskate study](https://graphics.cs.wisc.edu/Papers/2002/KSG02/)
motivates treating support positions as constraints during retargeting.
