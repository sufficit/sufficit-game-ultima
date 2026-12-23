# Frame rate of the Sufficit.Graphics scene on slow adapters

## Investigation

On 2026-12-23 the maintainer reported a near-zero frame rate, with the static
[pixel budget](../../decisions/scene-pixel-budget.md) already published. The cause on that
machine is not measured: no browser with a real GPU was reachable from this session.
Two gaps were found in the code:

- The page accepted any WebGPU adapter, including one emulated on the processor.
- The scene had no response to sustained slow frames on desktop GPUs.

## Changes

- `graphics-game.js` treats a software adapter as missing WebGPU, so the page takes its
  existing Babylon.js fallback. `?renderer=graphics` still insists on the scene.
- `GraphicsGameScene.OptionsFor` turns on dynamic resolution (33.3 ms target, down to half
  per axis), redraws far shadow cascades less often, limits animated shadow casters to
  30 m and uses 4 taps for local shadows.

A simulation of the library's own `RenderScale` with a 60 Hz display compared targets. With
20 ms, a fast GPU stayed at a reduced scale after a slow start; with 33.3 ms it returned to
full resolution. The simulation uses an assumed cost model, not GPU measurements.

## Validation and delivery

- JavaScript unit tests: 51 passed, including the new software adapter test.
- Not verified: frame rate and appearance on a real GPU.
