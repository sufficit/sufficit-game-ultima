# Player poses

Objective: give the dressed player authored poses for crouching, sitting,
lying, kneeling, dancing and idle gestures, sourced from libraries whose
licence allows the files and derived data in this MIT repository.
Follows [Player movement follow-up](PLAN-PLAYER-MOVEMENT-FOLLOWUP.md).

Acceptance criteria:

- Each shipped pose cites its source clip, licence and source file hash in
  [assets/LICENSE.md](../assets/LICENSE.md#authored-humanoid-motion).
- Crouch, sit, lie and kneel hold both soles, the pelvis or the knees on the
  support within 2 cm on level ground, with the dressed outfit and the
  1.90 m profile.
- Entering and leaving a pose blends without a pop and keeps the existing
  controls (C, X, Z, F and Space).
- Dance and idle gestures loop without a visible seam and stop on movement.
- RulesSmoke covers the pose data and Chromium covers the rendered contacts.

## Research (2026-11-29)

| Source | Licence | Format and rig | Relevant content | Decision |
| --- | --- | --- | --- | --- |
| [Quaternius Universal Animation Library](https://quaternius.com/packs/universalanimationlibrary.html), Standard | CC0 1.0 | GLB, 65-bone humanoid with Unreal mannequin names | `Crouch_Idle_Loop`, `Crouch_Fwd_Loop`, `Sitting_Enter`, `Sitting_Idle_Loop`, `Sitting_Talking_Loop`, `Sitting_Exit`, `Dance_Loop`, `Fixing_Kneeling`, `Idle_Talking_Loop`, `Interact`, `PickUp_Table`, `Push_Loop`, `Roll`, `Death01`, `Swim_*`, `Jump_Start/Loop/Land` | First source. Already used for `Walk_Loop`. Same bone names as the Innerscene skin. |
| [Quaternius Universal Animation Library 2](https://quaternius.com/packs/universalanimationlibrary2.html), Standard | CC0 1.0 | Same rig | `LayToIdle`, `Idle_FoldArms_Loop`, `Idle_No_Loop`, `Yes`, `Consume`, `Farm_Harvest`, `Farm_PlantSeed`, `Farm_Watering`, `ClimbUp_1m`, `Chest_Open`, `Walk_Carry_Loop`, `TreeChopping_Loop` | First source. Already used for the supine pose. Garden gestures suit the backpack and garden. |
| [KayKit Character Animations](https://kaylousberg.itch.io/kaykit-character-animations) | CC0 1.0 | FBX and glTF, `Rig_Medium` and `Rig_Large` | 150+ free clips: crouching, sneaking, sitting, lying-down idle, waving, cheering, interacting | Second source for lying idle and emotes. Needs retargeting from the KayKit rig. |
| [Human Basics](https://oudarya.itch.io/human-basics) | CC0 1.0 | FBX only | Standing, sitting and sleeping idles | Candidate for sleeping. Needs conversion and retargeting. |
| [CMU Graphics Lab Motion Capture Database](https://mocap.cs.cmu.edu/) via the [cgspeed BVH conversion](https://groups.google.com/g/bvhacker/c/r906SGjjcTA) | Free including commercial products; resale of the data is not allowed; citation requested | BVH, mocap skeleton | 2,548 motions including dance, sitting and gestures | Candidate for dance variety. Confirm the official FAQ wording before use. Avoid the AMASS copy, which is non-commercial. |
| [RancidMilk Free Character Animations](https://rancidmilk.itch.io/free-character-animations) | Custom: free to use and redistribute, not to sell the animations | FBX and glTF on a Quaternius model, root motion | 2,000+ clips retargeted from CMU | Convenient CMU retarget onto a Quaternius rig. Use only with the same terms recorded. |
| [100STYLE](https://ianxmason.github.io/100style) | CC BY 4.0 | BVH | 100 locomotion styles | Later, for walk styles. Requires credit. |
| [AIST++](https://google.github.io/aistplusplus_dataset/factsfigures.html) | Annotations CC BY 4.0; source videos under the AIST Dance Video DB terms | SMPL | Street dance | Rejected for now: the underlying database terms are unclear. |
| [Bandai Namco Research motion datasets](https://automaton-media.com/en/news/20220430-12213/) | CC BY-NC-ND 4.0 | BVH | Styled actions | Rejected: non-commercial and no derivatives. |
| [Mixamo](https://community.adobe.com/t5/mixamo-discussions/mixamo-faq-licensing-royalties-ownership-eula-and-tos/td-p/13234775) | Adobe terms; embedding allowed, redistributing raw files is not | FBX | Large library | Rejected: the repository publishes its source assets. |

The local Standard packs match the hashes already recorded for `Walk_Loop`
(`69591853…`) and `LayToIdle` (`8cee20ab…`).

## Pipeline

The current authored motion stores compact curves in C#
([PlayerAuthoredWalk.cs](../engine/Ultima.Simulation/PlayerAuthoredWalk.cs))
and drives the skin's mapped joints through the gameplay rig. Poses follow
the same path: sample the mapped bones of each clip relative to the pack's
rest pose, centre loops, store milliradian keys, and blend them by posture
weight. Feet, knees, hands and pelvis contacts still come from the C# solve.

## Checkpoints

1. Done. Research and source selection (table above).
2. Done. `dotnet run --project tools/Ultima.Tools -- export-poses SOURCE.glb
   --sha256 HASH --clips A,B --output engine/Ultima.Simulation` writes one
   generated partial per clip. The bind poses of the two rigs differ by up to
   140° per joint, so local rotations cannot be copied. The tool stores each
   joint's actor-space delta (animated world rotation times the inverse rest
   world rotation), converted to Babylon's mirrored import space, at 15 Hz
   as 16-bit values, plus the pelvis translation in millimetres. `A_TPose`
   exports as identity, which confirms that the pack's bind pose is its rest.
3. Done. Crouch: C blends `Crouch_Idle_Loop` onto the pelvis, spine, head,
   clavicles, arms and hands. The legs keep the contact solve and the
   existing 0.28 crouch depth. The `poses` scenario measured the head 0.48 m
   lower and 0.44 m further forward, with both feet within 0.1 mm of their
   standing height, in worker and main modes.
4. Blocked on a source. The Quaternius sitting clips are chair sits: the
   pelvis drops 0.375 m and moves 0.28 m back, which needs a seat, and no
   environment has seats yet. The F posture keeps the procedural ground sit.
   Unblock with a CC0 ground-sit clip (KayKit or Human Basics, both need
   retargeting) or with authored seats.
5. Done. Garden actions: gather plays `Farm_Harvest` (a bend, hand down to
   0.26 m in the source) and dig plays `Farm_PlantSeed` (right knee at 0.01 to
   0.02 m, pelvis at 0.38 to 0.40 m), both 1.4 times faster than the source.
   Their lowest hand position falls at half the clip, where the `hit`
   marker already was, so collection still triggers at the reach. The
   action layer also poses the legs and the pelvis. The `poses` scenario
   measured the dig knee 0.10 to 0.12 m below the ankle joints and the head
   down to 0.78 m, then a return to standing height, in worker and main
   modes. `backpack`, `outfit-posture`, `balance` and `input-devices` passed.
   Collecting takes longer than before: the marker now arrives after about
   0.9 s instead of 0.22 s. `Fixing_Kneeling` (5.2 s) and the inspect action
   remain unused.
   Delivery: commit `84a974c`. A parallel session's commit `1ae7018` had
   already shipped this work's `game-core.js` lines, which call
   `BeginPlayerAuthoredAction` and pass the action progress, before the
   engine exports existed. Between those two deployments a garden action
   on the dressed avatar could call a missing export (not observed).
   `poses` in both modes and `backpack` passed against the live `84a974c`.
6. Done (getting up). Leaving the supine posture with Z or Space plays
   `LayToIdle` (1.53 s): the supine pose drops at once because the clip starts
   in the same layout, the legs and pelvis come from the clip, and the player
   cannot move until it ends (`PlayerPosture.GetUp.cs`,
   `PlayerAuthoredLayers.GetUp.cs`). The clip's 0.15 m pelvis travel toward
   the feet is removed so the body neither jumps at the start nor at the end.
   The skin's pelvis correction toward the gameplay feet now scales with
   `1 - legWeight`, so clip-driven legs are not pushed up. RulesSmoke
   `PlayerGetUpChecks`; the `poses` scenario checks the seated rise and the
   final standing height in worker and main modes. Lying down itself keeps the
   fitted supine pose; a lying-idle clip from KayKit or Human Basics remains
   optional.
   Delivered in `4d12943`; `poses` (worker and main), `outfit-posture` and
   `balance` passed against that live build.
7. Done. Dance: G toggles `Dance_Loop` with its pelvis bob. Gestures: H
   cycles `Idle_FoldArms_Loop`, `Idle_Talking_Loop`, `Yes` (once) and
   `Idle_No_Loop`, then none. Walking, jumping or leaving the standing
   posture ends both. The gamepad maps Y to G and LB to H. Touch shows
   `Dançar` and `Gesto` buttons above the left stick (48 px targets) that
   send G and H through the keyboard bridge. The `poses`
   scenario checks the dance hand travel, the folded-arm hand positions and
   the return to standing in worker and main modes.
8. Pending. Record licences, validate, publish and convert this plan.

The workflow for movement, input and poses is summarised in the
[ultima-player-motion skill](../.agents/skills/ultima-player-motion/SKILL.md).

Delivery so far: commit `ab35182` passed `poses` in worker and main modes
and `input-devices` against the live build after a successful Pages run.

Crouched walking blends toward `Crouch_Fwd_Loop` with travel speed
(checkpoint 3 extension).

Gestures and crouched walking shipped in `4a4724b`. Pages deployed it in
`0c8d343` after newer pushes cancelled two runs. `poses` passed in worker and
main modes and `input-devices` passed against that live build.

Crouch depth follow-up (2026-11-29): the crouch now drops the pelvis
`PlayerPosture.CrouchDepth` (0.42 m, the clip's 0.447 m scaled to the 1.75 m
body) instead of 0.28 m, and takeoff and landing flexion keep 0.28 m. The
source crouch is a hunched sneak: its head sits 0.37 m above the pelvis.
The Innerscene neck is longer, so the full flexion folded the head to 0.72 m.
The crouch now keeps 60 % of the pelvis, spine and head rotation
(`CrouchTorsoFlexion`). The head rests at 1.01 m with the pelvis at 0.52 m
and both feet on the ground, in worker and main modes. Rendering checks
need a full app publish: main mode runs the engine assembly from the Blazor
build, and rebuilding `terrain-wasm` alone only updates worker mode.
Shipped in `fafa512`; `poses` passed in worker and main modes against the
live build, with the crouched head at 1.01 to 1.02 m.

The [relaxed crouch follow-up](activities/202612010042-relaxed-crouching-hands.md) lowered the hands
from the hips to the sides of the shins. The folded
forearms touch the shirt because the Innerscene chest is deeper than the
source mannequin's. The dance feet stay planted. No person has judged the poses yet.

Next action: checkpoint 6, lying and getting up, or a ground-sit source for
checkpoint 4.
