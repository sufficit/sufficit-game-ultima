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
- Branch run 51360528706 passed. Commit `d6d155f` reached `main` on 2026-12-23 and Pages run
  51363567728 passed every job: unit checks, build, the five release checks, packaging and
  deploy.
- Published site at 15:16 UTC: `build.json` reports `d6d155f` with the `graphics` renderer;
  the 4 page files and 65 loader files were served with their declared SHA-256.
- The cause of the reported frame rate remains unconfirmed until it is measured on that
  machine.

## On-screen measurement

On 2026-12-23 at 19:26 UTC the maintainer reported that the game is still unplayable on a real
machine, even with the image settings at the minimum. That suggests a cost that does not depend
on the resolution, but no timing from that machine exists yet.

- `?gpuTiming=1` now shows a panel over the scene (`js/graphics-timing.js`): adapter, frame rate,
  C#, encoding and GPU milliseconds, GPU passes and scene counts, with a button that copies them.
- JavaScript unit tests: 52 passed. The panel was not opened in a browser before publishing.
