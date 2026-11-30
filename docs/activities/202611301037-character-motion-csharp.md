# Character motion in C#

## Investigation

On 2026-11-29 the maintainer asked for the character motion work to move
from JavaScript to C#, keeping JavaScript for browser and renderer APIs
only. The motion path still made decisions in the browser: gamepad button
mapping, body turning, pose composition, posture joint angles, leg
quaternions, the supine fit, foot support and the action table.

### Inventory and result

| JavaScript | Logic still in JavaScript | Target |
| --- | --- | --- |
| `gamepad-input.js` | Button mapping, edge detection, held keys | Done: `PlayerGamepadButtons` |
| `game-core.js` `movePlayer`, `turnCharacter` | Close-view forward direction, body yaw smoothing | Done: `BrowserExports.PlayerTurn.cs`, `PlayerTurn` |
| `character-skin-preview.js` `blendPose`, leg pose loop | Composing bind rotation and authored delta, weights | Done: `PlayerAuthoredLayers.Bind.cs`; JavaScript slerps and writes |
| `character-rig.js` `applyPosture` | Crouch, sit, prone, crawl, tuck and arm-swing joint angles | Done: `PlayerPosture.Joints.cs` |
| `character-rig.js` `applyLeg`, `applyUpperBody`, `applySkinGait` | Leg quaternions, spine twist | Done: `PlayerLegRotations`, `DistributeSpineTwist`; channel copies stay |
| `character-rest-pose.js` | Supine fit, palm roll, contact offsets | Done: `PlayerRestFit` |
| `game-core.js` `applyCharacterLegs`, `stepSurfaceAt` | Platform support choice under each foot | Done: `PlayerStepSurfaces`, `SolvePlayerSupport` |
| `game-core.js` `fallbackActions`, `playCharacterAction` | Action durations, bend, reach and markers | Done: `PlayerActions` |
| `character-skin-preview.js` `fitLegs` (`aim`, `orient`) | Aligning skin bones to solved targets | Keep as scene-graph writes; targets already come from C# |
| `mouse-look.js` | Pointer lock and movement events | Keep (browser API) |

The renderer itself is a separate workstream (Sufficit.Graphics). This plan
moves logic, not drawing.

The renderer itself is a separate workstream (Sufficit.Graphics). This work
moved logic, not drawing.

## Changes

1. Done. Input and turning. `PlayerGamepadButtons` maps the standard button
   mask: A interacts, B or Start closes, R3 cycles the camera, X, Y and LB hold
   Space, G and H. `gamepad-input.js` now only reads the Gamepad API and sends
   the axes and the button mask; while a text field has focus it sends only
   the close buttons. `MovePlayer` returns the body yaw to apply, including the
   close-view aim and the pivot snap, and `TurnCharacterYaw` replaces the
   browser's yaw smoothing for the other characters. RulesSmoke
   `PlayerInputMappingChecks`; `input-devices` in worker and main modes,
   `camera-views`, `poses`, `step` and `office-table-jump` passed locally.
2. Done. Pose composition. The skin sends each pose joint's actor-space bind
   rotation once per load (`SetSkinBindRotations`), and `PlayerAuthoredLayers`
   returns the posed rotation (bind followed by the clip delta) instead of the
   delta. JavaScript only slerps the driven rotation toward it by the weight
   and writes the bone. RulesSmoke compares the composition with the matrix
   product the renderer used. `poses` in worker and main modes gave the same
   crouched head height as before (1.015 m), and `outfit-posture`, `balance`
   and `input-devices` (main) passed.
3. Done. Posture joint targets: `PlayerPosture.Joints.cs` writes the
   upper-body pitch, the prone, sit, arm-swing and leg weights and six
   targets per side, and `applyPosture` only blends them into the rig.
   Leg rotations: `PlayerLegRotations` solves the hip quaternion (pitch with
   the swivel twist) and the ankle quaternion (sole at its contact heading)
   for both legs in one `LegRotations` call; `applyLeg` and `applyLegs` only
   write them. Spine twist: `PlayerGaitPose.DistributeSpineTwist` shares the
   pelvis yaw between the lower spine and the chest, so `applySkinGait` only
   copies channels. RulesSmoke checks the seat targets and that the whole leg
   chain leaves the sole at its contact heading for any roll and swivel.
   `step` (worker and main), `skin-terrain`, `poses` (worker and main),
   `outfit-posture`, `camera-views` and `office-table-jump` passed locally.
   `poses` failed once mid-transition on a loaded host and passed on rerun
   with the live build's values. `skin-feet` fails the 1.90 m profile's head
   range (2.2 to 3.4 cm against 2.5 cm) on this build and on the live build
   alike; it predates this checkpoint and follows the longer stride.
4. Done. Rest-pose fitting. `PlayerRestFit` holds the supine segment table and
   solves the whole fit from the world positions of 26 joints in one call:
   it turns each segment toward its supine direction while moving the joints
   below it, rolls the head, rolls each hand onto its back and returns the
   visual offset. `character-rest-pose.js` reads the positions and writes the
   returned rotations in order. RulesSmoke covers the shortest-arc rotation,
   a segment turn and the pelvis support. `outfit-posture` measured the same
   lying gaps as the live build (within 1 mm) in worker and main modes, and
   `balance` passed in both modes. An `int[]` export reaches JavaScript as an
   `Int32Array`, whose `map` coerces results to numbers; use `Array.from`.
5. Done. Foot support. The browser uploads the world-space triangles of each
   enabled obstacle up to 1.5 m tall whenever obstacles change
   (`SetStepSurfaces`), and `PlayerStepSurfaces` answers support queries with
   a vertical ray over the shoe footprint, as the Babylon ray did.
   `SolvePlayerSupport` returns both soles' supports and the camera floor in
   one call, replacing the platform choice in `applyCharacterLegs`.
   RulesSmoke covers a slab top, the toe reaching its edge first and a top
   too high to step on. `step` (worker and main), `office-table-jump` (worker
   and main), `office-plant`, `office`, `skin-terrain`, `poses`,
   `camera-views` and `input-devices` (main) passed.
   While testing, `camera-views` and the office scenarios failed on the live
   build too: the world HUD radar added a second canvas inside
   `.environment__scene`, which the scene canvas style and the test
   selectors also matched. Both now target `#game-canvas`.
6. Done. Action timing. `PlayerActions` holds the fallback clips (the same
   values as the villager model package) and resolves each action, preferring
   the model package's clip and applying the dressed avatar's authored
   duration. `BeginPlayerAction` returns the resolved clip as JSON and starts
   the authored pose, replacing `BeginPlayerAuthoredAction` and the browser's
   `fallbackActions` table. RulesSmoke covers the resolution order;
   `backpack` and `poses` passed in worker and main modes.
## Validation and delivery

- RulesSmoke passed with new checks for each step, and the JavaScript suite
  passed (31 tests on the last commit).
- Commits: `d851811`, `4c2d51b`, `1951805`, `09d433a`, `59c563d`, `1883151`
  and `9d406c6`. Successive pushes cancelled several Pages runs; `cb0af10`
  deployed the first three and `25c594a` deployed the rest.
- Against the live build `25c594a`, `input-devices` and `poses` passed in
  worker and main modes, and `outfit-posture`, `step`, `office-table-jump`,
  `camera-views`, `backpack` and `balance` passed in worker mode.
- Limitations: `skin-feet` fails the 1.90 m profile's head-range threshold
  (2.2 to 3.4 cm against 2.5 cm) on these builds and on the build before
  them. It follows the longer stride and is tracked in the
  [player movement follow-up](../PLAN-PLAYER-MOVEMENT-FOLLOWUP.md). `poses`
  failed once mid-transition on a loaded host and passed on rerun.
