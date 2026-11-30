# Directional canopy response

## Investigation

Local samples drove the lean of the garden plants, but a second animation
deformed the foliage along two model-space axes with shared oscillators.
The deformation could oppose the wind and appear synchronized across trees.

## Changes

- Drive both the rooted lean and the vertex flex from the same local wind
  vector. Damp each instance separately and return to rest when the flow stops.
- Use height-weighted flex on the solid procedural crown and preserve the
  hinged leaf-card weights for the low-poly foliage.
- Keep shared mesh geometry. Pass a local two-component vector per instance
  to the Standard and PBR vertex shaders through the Babylon material plugin.
  Preserve generated textures by attaching the plugin to the crown's own material.
- Use separate mutable buffer values for each plant because Babylon initially
  copies the prototype value by reference.

## Validation and delivery

- RulesSmoke passed 369 checks. The JavaScript suite passed 31 tests, including
  cardinal vectors with arbitrary model yaw, reversal, and calm conditions with rain.
- Terrain WASM and Release Blazor publishing passed.
- Local and published Chromium checks measured actual mesh transforms against
  the sampled wind and confirmed both shader attributes on ready effects in
  WebGL and WebGPU. Both tree models were checked across main and worker modes.
- WebGL scene captures were inspected. WebGPU screenshots from the headless
  host were blank on the baseline and changed builds, so that path was checked
  through shader compilation and bound data.
- GitHub Pages served code commit `973c167`.
  [Delivery run](https://github.com/sufficit/sufficit-game-ultima/actions/runs/46431204746).
