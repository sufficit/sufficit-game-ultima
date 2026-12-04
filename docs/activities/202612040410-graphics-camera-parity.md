# Camera view and input parity in Graphics

## Investigation

The renderer migration tracked the [camera scenario](202612040310-graphics-renderer-parity.md)
as unverified on Graphics. Its assertions read Babylon's internal camera
and character nodes. The Graphics worker also cycled its view internally
without delivering the corresponding mouse-look transition to the
browser input bridge.

## Changes

- Use a common camera-frame shape in the browser scenario. Graphics
  supplies the rendered camera, body visibility and rendered ankle
  offsets through its query bridge. The Babylon adapter reads the same
  quantities from the active scene. These are measured positions and
  visibility, not values inferred from the requested camera preset.
- Forward Graphics view changes to the same browser mouse-look callback
  used by Babylon. Keyboard and mouse transitions can request pointer
  lock. A gamepad transition activates close-view look without capturing
  the pointer. Leaving the close view releases capture.

## Validation and delivery

The existing Chromium `camera-views` scenario passed on both the
Graphics WebGPU worker and the Babylon WebGL worker in the garden and
office. Both used the local Release fixture at 1200 × 800. The Graphics
worker was built with AOT. The test exercised middle click, the gamepad
R3 button, V, the panel button, arrow look, mouse look, wheel zoom,
Escape, retraction at the office wall and ankle reach while strafing.
It also checked that R3 did not capture the mouse.

The Release publish, RulesSmoke and all 44 JavaScript tests passed.
The renderer default is unchanged. The
[renderer migration plan](../PLAN-GRAPHICS-RENDERER.md) remains open for
the other input-device scenarios and the daytime frame budget.
