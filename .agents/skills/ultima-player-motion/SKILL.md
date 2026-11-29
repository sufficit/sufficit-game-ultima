---
name: ultima-player-motion
description: Tunes and validates Ultima's player movement, jump, input bindings and authored poses. Use when changing walking or running pace, turning, jumping, gamepad or touch controls, or adding crouch, sit, lie, kneel, dance or idle poses.
---

# Ultima player motion

The player's movement and posture run in C# under `engine/Ultima.Terrain`.
The browser renders the result and forwards input. Units are metres, seconds
and radians. +Z is forward, +Y is up, and yaw 0 faces +Z.

## Where things live

- Pace, steering, pivot and collision sweep:
  `PlayerMovement.cs` and `PlayerMovement.Steering.cs`.
  Marker gait: 3.5 m/s walk and 6.5 m/s run. The dressed avatar's
  natural gait: `NaturalWalkSpeed` 1.75 m/s and 4.15 m/s run. Steering turns
  the heading at 12 rad/s walking and 8 rad/s running. Turns beyond about
  126° use the planted pivot for `PivotDuration` (0.32 s).
- Stride and cadence: `PlayerFootContacts.StrideMultiplierAt`. Keep the
  cadence near 1.37 cycles per second when changing pace. Raise the stride
  with the pace, then check the head range in `skin-feet`.
- Jump and postures: `PlayerPosture.cs` and `PlayerPosture.Jump.cs`.
  Takeoff loads for `TakeoffDelay` (0.10 s) and leaves at `TakeoffSpeed`
  (3.5 m/s, apex about 0.62 m). Landing flexion scales with impact speed.
  Posture channels: 1 height above support, 2 crouch depth (includes takeoff
  and landing flexion), 3 prone, 4 sit, 6 leg tuck, 7 crawl, 10 arm swing.
  `src/wwwroot/js/character-rig.js` (`applyPosture`) and
  `character-skin-preview.js` read the same channels.
- Input: `PlayerInput.cs` maps keys. `src/wwwroot/js/gamepad-input.js` polls
  the standard gamepad: A interacts, B or Start closes, X jumps, R3 cycles
  the camera. The touch `Pular` button and the X button send `Space`
  through the same bridge as the keyboard.
- Authored curves: `PlayerAuthoredWalk.cs` samples the CC0 Quaternius
  `Walk_Loop`. Record every new source clip and its file hash in
  `assets/LICENSE.md`. Pose sources and the selection rationale are in
  `docs/PLAN-PLAYER-POSES.md` while that plan is open.

## Choosing pose sources

Use CC0 packs on the Unreal mannequin bone names first. The Quaternius
Universal Animation Library Standard packs match the Innerscene skin's bone
names and already supply crouch, sit, kneel, dance, idle and garden clips.
Retarget KayKit or CMU-derived motion only with its licence recorded. Do not
commit Mixamo files, non-commercial datasets or sources whose redistribution
terms are unclear. The repository publishes its assets.

## Validate a change

1. `dotnet run --project tests/RulesSmoke -c Release`. Movement checks are in
   `PlayerMovementChecks.cs`, jump phases in `PlayerJumpChecks.cs`.
2. `node --test tests/*.test.mjs`.
3. Publish locally and serve the `wwwroot` with an SPA fallback. Build the
   terrain WebAssembly into it with `scripts/build-terrain.sh <wwwroot>/terrain-wasm`
   and refresh `scripts/build-assets.sh` and `scripts/build-models.sh` first.
4. Run the Chromium scenarios with `ULTIMA_SITE=<local url>`:
   `input-devices`, `office-table-jump`, `outfit-posture`, `balance`, `step`,
   `camera-views` and `collision`. Run both modes with `ULTIMA_MODE=main`
   for input changes.
5. The `collision` scenario waits for the dressed avatar and fixes the
   simulation step through `globalThis.ultimaFixedStep`. Read speeds and
   frame counts from its gait log, not from wall time. Software rendering on
   a loaded host slows simulated time, so wall-clock waits need margin.
6. After pushing, check the Pages run, the live `build.json` and one scenario
   against the production URL with `ULTIMA_BUILD=<sha>`.

Report what a person still needs to judge, such as the feel of a turn or a
jump. Tests confirm the numbers, not the feel.
