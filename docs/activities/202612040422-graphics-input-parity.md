# Keyboard, touch and gamepad parity in Graphics

## Investigation

The [renderer parity review](202612040310-graphics-renderer-parity.md)
identified the mobile input scenario as unverified on Graphics. The
scenario initially waited for a Babylon-specific avatar readiness field.
After checking the actual rig on Graphics, the movement and device
checks passed and the tap jump reproduced a missing renderer
integration. The worker received the shared input but did not advance
the existing player jump controller.

## Changes

- Use the animated avatar's rendered ankle reading as the Graphics
  readiness signal in the shared browser scenario. Keep the Babylon
  readiness check and assert the selected renderer before sending input.
- Route the Graphics keyboard and gamepad jump through the engine's
  existing jump input and posture controller once the rig is ready.
  Advance the vertical motion from the solved floor support and keep
  jump displacement separate from the camera's ground height. Apply
  the launch and landing leg flex to the character frame.
- Clear jump displacement and posture state when resetting or relocating
  the player, and report the rendered height to browser probes and ticks.

## Validation and delivery

The `input-devices` browser scenario completed on the Graphics WebGPU
and Babylon WebGL workers in Chromium, using a 390 × 844 touch-enabled
viewport and a simulated standard-mapping gamepad. The Graphics worker
was built with Release AOT. The test verified keyboard movement,
text-field focus, stick dead zone, gamepad disconnect, suppression of
unchanged gamepad messages, touch pointer ownership and cancellation,
the tap and held jumps, and conversation open and close controls.

The measured tap and held jump peaks were 0.61 m and 0.87 m on Graphics
and 0.64 m and 0.85 m on Babylon in the recorded runs. They are
individual samples, not calibration constants.

The Graphics `camera-views` regression passed in the garden and office.
Release publish, RulesSmoke and all 44 JavaScript tests passed.
The [renderer migration plan](../PLAN-GRAPHICS-RENDERER.md) remains open
for other parity checks and the daytime frame budget.
