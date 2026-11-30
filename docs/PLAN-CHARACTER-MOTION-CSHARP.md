# Character motion in C#

Objective: move the character motion and pose logic that still runs in
JavaScript into C# under `engine/Ultima.Terrain`, at the maintainer's request
on 2026-11-29. JavaScript keeps only what needs browser or renderer APIs:
reading the Gamepad API, DOM events, and Babylon scene-graph writes.

Acceptance criteria:

- Every decision in the motion path (input mapping, turning, posture angles,
  pose composition, support selection, rest fitting, action timing) is made
  in C# and covered by RulesSmoke.
- The JavaScript side forwards raw input and applies the values C# returns,
  without game rules of its own.
- `input-devices`, `camera-views`, `poses`, `step`, `office-table-jump`,
  `outfit-posture` and `balance` pass in worker and main modes.

## Inventory (2026-11-29)

| JavaScript | Logic still in JavaScript | Target |
| --- | --- | --- |
| `gamepad-input.js` | Button mapping, edge detection, held keys | Done: `PlayerGamepadButtons` |
| `game-core.js` `movePlayer`, `turnCharacter` | Close-view forward direction, body yaw smoothing | Done: `BrowserExports.PlayerTurn.cs`, `PlayerTurn` |
| `character-skin-preview.js` `blendPose`, leg pose loop | Composing bind rotation and authored delta, weights | Done: `PlayerAuthoredLayers.Bind.cs`; JavaScript slerps and writes |
| `character-rig.js` `applyPosture` | Crouch, sit, prone, crawl, tuck and arm-swing joint angles | Done: `PlayerPosture.Joints.cs` |
| `character-rig.js` `applyLeg`, `applyUpperBody`, `applySkinGait` | Mapping frame channels to joint rotations | C#: per-joint rotation packet |
| `character-rest-pose.js` | Supine fit, palm roll, contact offsets | C# |
| `game-core.js` `applyCharacterLegs`, `stepSurfaceAt` | Platform support choice under each foot | C#, with the scene boxes it already has |
| `game-core.js` `fallbackActions`, `playCharacterAction` | Action durations, bend, reach and markers | C#: villager actions from the model package, authored durations |
| `character-skin-preview.js` `fitLegs` (`aim`, `orient`) | Aligning skin bones to solved targets | Keep as scene-graph writes; targets already come from C# |
| `mouse-look.js` | Pointer lock and movement events | Keep (browser API) |

The renderer itself is a separate workstream (Sufficit.Graphics). This plan
moves logic, not drawing.

## Checkpoints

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
3. In progress. Posture joint targets: done. `PlayerPosture.Joints.cs` writes
   the upper-body pitch, the prone, sit, arm-swing and leg weights and six
   targets per side after the posture channels, and `applyPosture` only
   blends them into the rig. RulesSmoke checks the seat targets;
   `outfit-posture` (worker and main), `poses`, `balance` and
   `office-table-jump` passed. Pending: the gait mapping in `applyLeg`,
   `applyUpperBody` and `applySkinGait`.
4. Pending. Rest-pose fitting in C#.
5. Pending. Foot support selection in C#.
6. Pending. Action timing in C#.
7. In progress. Checkpoints 1 to 3 shipped in `d851811`, `4c2d51b` and
   `1951805`. Newer pushes cancelled their Pages runs, and `cb0af10` deployed
   them. Against that live build `input-devices` and `poses` passed in worker
   and main modes, and `outfit-posture` and `camera-views` passed.

Next action: the gait mapping in `applyLeg`, `applyUpperBody` and
`applySkinGait` (checkpoint 3).
