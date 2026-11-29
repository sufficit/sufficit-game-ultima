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
2. In progress. `collision` findings:
   - The load gate pinned `character.villager v4` while the game ships v5.
     Fixed with a prefix match.
   - The scenario raced the dressed avatar, which loads after the world and
     switches the player to the natural gait. Runs measured either avatar.
     Fixed by waiting for `skinPreview` to be ready.
   - Pending. The gait probe fixes `engine.getDeltaTime` at 1/60 s, but the
     simulation step follows the real frame time. Under software rendering
     (about 20 frames per second here) the reported speeds are three times
     the real pace (5.25 for the 1.75 m/s walk) and frame-count checks such
     as `PivotFrames >= 3` under-count. The probes need the simulation's own
     step, and the pace thresholds need the dressed avatar's values.
   - Pending. With the dressed avatar these checks failed in one full run:
     walking around a character after an impact within 1.3 s, standing sway
     below 0.002 (measured 0.014 to 0.018), sole within 4 cm of a log, and
     `remoteShadow` reading a missing shadow generator.
3. Done, cause not reproduced. `camera-views` failed seven times at the
   garden zoom limit on builds `8c5cb1f` and `db62ec3`, then passed on the same
   `8c5cb1f` artifact, on `9a88789` and on production `e55ba5a` without a
   game change. At spawn the close camera reaches 3.80 m on both builds. The
   check waits four seconds of wall time for a zoom that settles in simulated
   time, so a loaded host is the likely cause. The check now reports the
   reached distance and the camera pose when it fails.
4. Pending. Jump and limb motion: inspect the current jump sequence and limb
   animation, agree the target with the maintainer, implement and validate.
5. Pending. Publish, verify the live build and record the delivery.

Next action: publish checkpoints 1 to 3, then inspect the jump sequence.
