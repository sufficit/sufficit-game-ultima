# Composable effects in the model preview

## Investigation

The model preview already had orbit controls and a light indicator. It did
not expose the scene's environmental effects. Sufficit Graphics supplies
wind response on vegetation materials, rain, and animated water surfaces.

## Changes

Added independent switches for wind, water, and rain. Wind bends the pine,
fern, flowers, shrub, and grass
and raises the pond's waves. Rain drives surface ripples when water is on.
The scene keeps the selected effects when switching models.

WebGPU uses Sufficit Graphics for all three effects. The WebGL fallback
uses a ground-anchored plant pivot, a modest animated water grid, and
wind-drifted rain lines. The fallback surface uses lighting and procedural
ripples. Planar reflections and depth-based
refraction are provided by WebGPU. The fallback preserves camera angles when framing new models.

## Validation and delivery

- Release publish, RulesSmoke, repository tool checks, and all 22 JavaScript
  tests passed.
- Chromium with SwiftShader drove the three switches on both renderer paths.
  The captures showed vegetation moving, water appearing, and rain mixing
  with both. Switching from pine to fern retained all three settings, and
  turning the switches off cleared the effects. A separate test verified
  that the shrub responds to wind in the expanded catalog.

- GitHub Pages build `0c8d343548cb5090913c8795d5a2c02c07ae7be2` passed the same mixed-effects, disable, and shrub checks on both renderers. [Deployment workflow](https://github.com/sufficit/sufficit-game-ultima/actions/runs/46328166777).
