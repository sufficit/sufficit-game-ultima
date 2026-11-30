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
([PlayerAuthoredWalk.cs](../engine/Ultima.Terrain/PlayerAuthoredWalk.cs))
and drives the skin's mapped joints through the gameplay rig. Poses follow
the same path: sample the mapped bones of each clip relative to the pack's
rest pose, centre loops, store milliradian keys, and blend them by posture
weight. Feet, knees, hands and pelvis contacts still come from the C# solve.

## Checkpoints

1. Done. Research and source selection (table above).
2. Done. `dotnet run --project tools/Ultima.Tools -- export-poses SOURCE.glb
   --sha256 HASH --clips A,B --output engine/Ultima.Terrain` writes one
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
4. Pending. Sit on the ground and on authored seats: `Sitting_Enter`,
   `Sitting_Idle_Loop`, `Sitting_Exit`.
5. Pending. Kneel for garden actions: `Fixing_Kneeling`, `Farm_PlantSeed`,
   `Farm_Harvest`.
6. Pending. Lie and get up: keep the fitted supine pose, add `LayToIdle` for
   standing up, and evaluate a KayKit or Human Basics lying idle.
7. In progress. Dance: G toggles `Dance_Loop` with its pelvis bob, and
   walking ends it. The `poses` scenario measured 0.16 to 0.17 m of hand
   travel within one second and a return to standing height after walking.
   Pending: `Idle_FoldArms_Loop`, `Idle_Talking_Loop`, `Yes`, `Idle_No_Loop`
   and a control to choose them, plus a dance control on gamepad and touch.
8. Pending. Record licences, validate, publish and convert this plan.

The workflow for movement, input and poses is summarised in the
[ultima-player-motion skill](../.agents/skills/ultima-player-motion/SKILL.md).

Delivery so far: commit `ab35182` passed `poses` in worker and main modes
and `input-devices` against the live build after a successful Pages run.

Known limits of the first poses: the crouch keeps the idle upper body while
walking crouched (`Crouch_Fwd_Loop` is not used yet), the dance feet stay
planted by the contact solve, and no person has judged either pose.

Next action: checkpoint 4, sitting, with the enter and exit clips.
