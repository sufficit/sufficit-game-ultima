# Player movement follow-up

Objective: raise the dressed avatar's walking pace without a hurried cadence,
restore the Chromium scenarios that give movement evidence, and improve the
jump and the limb motion the maintainer asked about on 2026-11-29.
Follows [Player movement response](activities/202611291910-player-movement-response.md).

Acceptance criteria:

- The walking pace is higher than 1.50 m/s and its cadence is not higher than
  before. RulesSmoke passes.
- `collision` runs to completion against the current build with measurements
  that do not depend on the renderer's frame rate.
- `camera-views` passes against the deployed build, or its failure has a
  recorded cause.
- The jump and limb motion changes are agreed with the maintainer, built and
  validated.

Checkpoints:

1. Done. The dressed avatar walks at 1.75 m/s on a 1.10 stride multiplier
   (about 1.28 m per cycle). The cadence is 1.371 cycles per second against
   1.376 before, so the arm and wrist springs see the same rhythm. A 1.20
   multiplier raised the measured head range to 2.8 cm and was rejected.
   Below half the walking pace the stride stays at 0.94.
2. Done. `collision` findings and fixes:
   - The load gate pinned `character.villager v4` while the game ships v5.
     Fixed with a prefix match.
   - The scenario raced the dressed avatar, which loads after the world and
     switches the player to the natural gait. Runs measured either avatar.
     Fixed by waiting for `skinPreview` to be ready.
   - The gait probe fixed `engine.getDeltaTime`, but since `049ee96` the
     simulation step comes from the frame time. Under software rendering the
     reported speeds were three times the real pace and frame-count checks
     under-counted. Fixed: the renderer honours `ultimaFixedStep` and reports
     `ultimaFrameStep`, the scenario runs contacts and gait on a 1/60 s step,
     and its limits count simulated time.
   - Pace thresholds written for the 3.5 m/s marker now use the dressed
     avatar's 1.75 and 4.15 m/s. Standing sway allows the dressed avatar's
     balance motion (measured 0.011 to 0.018 rad against a 0.03 limit).
   - With these fixes a full run measured: walk 1.750 m/s, run 4.125 m/s,
     diagonal 1.750 m/s with 3 mm heading error, planted-foot slide below
     1e-6 m in straight, turning and reversing gait, pivot drift 0, pivot
     reach 0.19 m and width 0.29 m over 6 frames at the 0.32 s pivot.
   - Done on 2026-11-30. The scenario's last three blockers were test
     assumptions. The log contact probe measured the sole centre while the
     engine supports the whole shoe footprint, so it now reports the highest
     bark under the same footprint (0.19 m ahead, 0.16 m behind, 0.06 m to
     each side); every sole was within 4 mm of its support. The remote shadow
     checks expected a shadow generator, which the game disables under
     software rendering by design; they are skipped and logged when none
     exists. The arm-contact check required an elbow bend above 0.1 rad, but
     the dressed avatar's gait drives the elbows every frame and the
     shoulders separate the arms alone; it keeps the no-overlap and
     no-displacement requirements and logs the bend. `collision` then passed
     end to end against the live build `25c594a`.
3. Done, cause not reproduced. `camera-views` failed seven times at the
   garden zoom limit on builds `8c5cb1f` and `db62ec3`, then passed on the same
   `8c5cb1f` artifact, on `9a88789` and on production `e55ba5a` without a
   game change. At spawn the close camera reaches 3.80 m on both builds. The
   check waits four seconds of wall time for a zoom that settles in simulated
   time, so a loaded host is the likely cause. The check now reports the
   reached distance and the camera pose when it fails.
4. Done, pending the maintainer's review of the feel. The request was read
   as the jump sequence and the limbs during it. Before, Space launched at
   once, the pose in flight was a 0.2 rad tuck, the legs kept part of the
   walk cycle in the air and the landing had no reaction. Now:
   - The legs load for 0.10 s (`PlayerPosture.TakeoffDelay`) while the arms
     swing back, then the feet leave the ground at the same 3.5 m/s.
   - In flight the arms rise forward with the ascent, the knees tuck most
     while rising and open before the ground returns, and the walk cycle
     fades out.
   - The knees absorb the landing in proportion to the impact speed and
     recover in about 0.4 s. A step off a low ledge barely flexes them.
   - Posture channel 10 carries the arm swing. The crouch channel carries
     the takeoff and landing flexion, so the leg solve and the dressed skin
     follow without new paths.
   Evidence: RulesSmoke `PlayerJumpChecks` (takeoff delay, apex 0.62 m and
   flight time unchanged, tuck, arm rise, landing flexion, short drop).
   Local Chromium `office-table-jump`, `outfit-posture`, `balance` and `step`
   passed. Side-view captures of takeoff, flight and landing were inspected.
   Controller and touch jump were added on 2026-11-29 at the maintainer's
   request: X / square on a standard-mapped controller and a Pular button
   beside the camera stick. Both send the Space key through the input
   bridge. Gamepad polling moved to `src/wwwroot/js/gamepad-input.js`, which
   brought `game.js` from 779 to 736 lines. `input-devices` jumps with both
   controls in worker and main modes, locally and against the live build
   `465ba24`. Remote avatars still do not show the jump.
5. Done. Published: checkpoints 1 and 3 in `7808175`, checkpoint 4 in
   `941a7da`. The [Pages run](https://github.com/sufficit/sufficit-game-ultima/actions/workflows/pages.yml)
   for `941a7da` succeeded, the live `build.json` reported it, and
   `office-table-jump` and `outfit-posture` passed against the live build.
   The scenario fixes of checkpoint 2 are in `dac8932`, also verified live.
   `office-table-jump` sampled the root during the new landing flexion and
   failed once on the live build (floor height -0.089 m). It now waits for
   the height to stop changing and passed three live runs in a row.

Limitations: the test host ran at a load average near 60 during this work.
`skin-feet` passed one of six runs on the build that predates these changes
and fails at the same thresholds afterwards, so it gave no gait evidence.
No person has judged the feel of the walk, the turn or the jump yet.

`camera-views` waited four wall seconds for the close zoom and for a walk in
the office. At a load average of 65 it failed there on the local build and on
production `dac8932`, while a direct trace walked the same route in about
1.6 s. The zoom checks now allow 15 s and passed twice locally.

Walking hitch, fixed on 2026-11-30. A per-frame trace on the flat office
floor at a fixed 1/60 s step showed the cause: the pelvis fell up to 2.8 cm in
one frame while the swinging foot reached 0.32 to 0.35 m ahead just before
touchdown, and rose 2.6 cm in one frame when the trailing foot lifted. Easing
every drop had held the planted foot off the floor, so `PlayerSwingEase` now
limits only what a swinging leg (lift above zero) may demand, at 0.6 m/s, and
the pelvis rise, at 0.6 m/s, relative to the ground. Supporting legs still
lower the pelvis at once. The easing applies to the dressed avatar when both
supports are within 5 mm of each other; on uneven supports a landing foot fell
short of its target and slid (5.6 cm on the hill without this gate).
- Head bob on the flat office floor (range / largest single-frame change):
  default body 1.33 / 1.00 cm before, 0.52 / 0.37 cm after; 1.90 m body
  3.42 / 1.61 cm before, 2.06 / 1.06 cm after.
- `collision` (planted slide, swing, turns and reversals), `skin-terrain` and
  `step` in worker and main modes, `poses`, `outfit-posture`,
  `office-table-jump`, `balance`, `camera-views` and `input-devices` passed.
- The live build `ba90e02` already lets a planted dressed foot drift 1 to 2 cm
  on the garden hill (below the 2.5 cm threshold); it was about 0 on earlier
  builds, and it predates this change.
- Delivered in `99a4b0e` and verified live: head bob 0.48 / 0.36 cm
  (default) and 1.96 / 1.06 cm (1.90 m body); `collision`, `skin-terrain`,
  `step` and `poses` passed against that build.
- `skin-feet` no longer fails the 1.90 m head range in these runs (1.2 cm);
  its wrist-lag and ankle-pitch thresholds still fail intermittently on both
  this and the live build.

Planted-foot drift, fixed on 2026-11-30. `skin-terrain` reported 8 to 14 mm
of dressed ankle drift. Logging each support episode showed the procedural
ankle target moving by the same amount, so the dressed rig followed
faithfully. The slide happened in the first and last frames of a swing:
the natural gait lifts the sole with the square of its arc, so it stays
within 2 mm of the ground for the first 5 % of the swing while the
horizontal blend had already started. A 5 % hold removed the slide but left
the lifted foot 3.8 cm behind the body, which `collision` rejects. The soft
swing in `PlayerFootContacts.SwingBlend` now waits 1 % of the swing, eases
its travel in over 16 % instead of 12 % and finishes 2.5 % before touchdown.
RulesSmoke checks that a natural-gait sole within 2 mm of the ground moves
less than 7 mm (17 mm before, 6.3 mm after; part of it is the ankle rolling
as the pitch settles). The quadratic lift onset stays: RulesSmoke requires a
soft vertical onset. On a local build, `skin-terrain` measured the dressed drift at
5.2 mm at most (8 to 14 mm before) in worker and main modes; `collision`
passed in both modes with the lifted foot at most 1.8 cm behind the body
(2.5 cm limit; 0.5 to 1.5 cm on the live build before), and `step` and
`poses` passed. Delivered in `4831aa4` and verified live: `skin-terrain` passed
in worker and main modes with at most 5.2 mm of dressed drift, and
`collision` passed in main mode with the lifted foot 1.8 cm behind.

`skin-feet` flakiness, fixed on 2026-11-30. The scenario sampled the walk
every 65 ms of wall time. On a loaded host the game rendered fewer frames,
so the 22 samples covered less of a stride and missed the wrist and ankle
extremes. Against the live build it failed five of six runs, on the
1.90 m body's left wrist (0.0975 to 0.098 rad against 0.10). It now fixes
`ultimaFixedStep` at 1/60 s and samples every four simulated frames, with
the stop and settle waits also counted in frames. Against the same live
build it passed four of four runs in worker and main modes, with wrist
motion of at least 0.102 rad and the 1.90 m head range at most 1.8 cm.

Next action: the maintainer judges the feel of the walk, turn and jump
(checkpoint 4); then convert this plan into an activity. No technical
follow-up remains open. Poses continue in
[Player poses](PLAN-PLAYER-POSES.md).

Note (2026-11-30): the head range limits quoted above were replaced. The walking
hips now vault over the stance leg and `skin-feet` requires a head range between
3.0 and 9.5 cm. [Walking hips vault](activities/202611302330-walking-hip-vault.md)

Note (2026-12-21): a jump press made in the air now waits up to 0.12 s for the
touchdown ([decision](../decisions/jump-buffer-and-frame-budget.md)), so a press
just before landing does not have to be repeated. Evidence: RulesSmoke
`PlayerJumpBufferChecks`. The feel is still the maintainer's to judge. The same day a press
made up to 0.10 s after walking off a ledge became a jump from the falling feet
([decision](../decisions/ledge-jump.md)); evidence: RulesSmoke `PlayerLedgeJumpChecks`.
