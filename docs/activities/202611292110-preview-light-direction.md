# Light direction in the model preview

## Investigation

The model preview showed the effect of the main light without exposing its
direction. WebGPU uses the renderer's directional sun. The WebGL preview
uses an existing hemispheric light with a defined bright pole.

## Changes

A light indicator in the viewport shows the projected source direction,
with a depth label for light in front of or behind the model relative to
the camera. WebGPU projects the direction opposite the sun rays in C#.
WebGL projects the hemispheric light's bright direction through Babylon's
view matrix. Both update the same indicator. Pointer gestures pass through
its overlay. Both renderers use their existing lights and camera controls.

## Validation and delivery

- Release publish, RulesSmoke, the repository tool checks and all 22
  JavaScript tests passed.
- Chromium verified both renderers with SwiftShader. The indicator followed
  the orbit, changed between front and back, stayed steady on zoom, and
  remained visible after switching to another model.

- GitHub Pages build `ab35182c64682df12ee11a013f8f25d7cb752d41` includes the change from `bab434b`. The same browser checks passed on the published preview. [Deployment workflow](https://github.com/sufficit/sufficit-game-ultima/actions/runs/46326928889).
