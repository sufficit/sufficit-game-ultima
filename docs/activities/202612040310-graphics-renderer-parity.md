# Graphics renderer parity and Standard frame pacing

## Investigation

The [renderer migration](../PLAN-GRAPHICS-RENDERER.md) requires Chromium scenario
parity and a separate check of the [Standard frame budget](../../ARCHITECTURE.md#rendering-performance-targets).
The browser matrix used the local Release AOT artifact for `98103f2` with a
disposable loopback API. Follow-up checks used the local Release AOT artifact for
`9b343a2`, which includes the subsequent office hair fidelity changes.

## Changes

This activity records the test results. Checkpoint 9 stays open while the failed
cases and the frame budget are unresolved.

## Validation and delivery

| Result | Chromium scenarios |
| --- | --- |
| Passed on Graphics and Babylon workers | `office-cast`, `office`, `shared-environment`, `backpack`, `world-undo`, `tunnel`, `clock`, `hud-status`, `character-profile`, `mobile-layout`, `local-preferences` |
| Passed on Graphics with the server fixture and on Babylon main thread | `guardian-turn-acceptance` |
| Matched across renderers | `lantern-parity`, `placement-parity`; `light-parity` on the main thread for each renderer |
| Passed on Graphics | `graphics-host`, `graphics-workshop`, `graphics-resolution`; `graphics-game` on the isolated worker and main-thread replay at `9b343a2` |
| Passed on Babylon only | `input-devices`, `camera-views`, `terrain-seams`, `terrain-cache` |
| Failed on both paths | `browser-services` at catalog/verified GLB readiness; `garden` and `dialog-log` at the expected unavailable-provider message |

`world-undo` uses the site's default renderer. A second local copy explicitly
selected Graphics and the test reported `core: graphics`. The same configuration
was used to verify the Graphics result for `browser-services`. The shared API run
of `graphics-game` stalled near spawn with seven remote avatars. Both isolated
runs passed; collisions between the player and those remotes were not isolated in
the shared run. The Babylon worker light test did not vary the scene's luminance
when the fixture fixed the page clock. The Babylon main-thread repetition passed.

The Graphics input test waits for a `skinPreview` readiness field, the camera
test reads `BABYLON` internals, and the terrain scenarios use Babylon-specific
terrain and cache readings. These failures leave those cases unverified on Graphics.

### Standard frame pacing

The garden replay used headed Chromium `158.0.8127.88`, the AMD Radeon RDNA 2
integrated GPU (RADV Raphael), a 1280 × 720 viewport at DPR 1, and normal display
synchronization. The idle animation-frame p95 was 10.1 ms. Each cell below is
the median of three six-second trials. FPS comes from the number of rendered
frames over their elapsed time. The p95 uses intervals between Graphics GPU
submissions or Babylon scene render callbacks. Clear weather used an alternating
camera turn. Heavy rain used forward input from spawn after the rain settled.
The same input took Graphics approximately 22 m and Babylon approximately 10 m
in the default replay, so the rain runs exercise different stretches of the garden.

| Standard with default resolution policy | Render size | Clear FPS / p95 | Heavy rain FPS / p95 |
| --- | --- | ---: | ---: |
| Graphics worker, WebGPU | 1280 × 720 | 56.2 / 19.1 ms | 55.5 / 20.0 ms |
| Babylon worker, WebGL | 896 × 503 | 55.0 / 21.7 ms | 54.4 / 21.7 ms |
| Babylon main thread, WebGL fallback | 896 × 503 to 1088 × 612 | 58.4 / 18.9 ms | 58.6 / 18.5 ms |

Graphics submitted 7.7% of clear-weather intervals and 19.5% of wet intervals
within 16.67 ms at the median trial. The production Graphics gameplay host uses
the worker. Its supported fallback starts Babylon WebGL. The standalone Graphics
main-thread scene has separate smoke coverage in the table above.

The control pinned the world clock to `2026-11-30T12:00:00Z` and the render size
to 1280 × 720 on each path. Other workspace builds ran during some control
trials. The control identifies a case to reproduce in isolation for profiling.

| Native resolution, fixed daylight | Clear FPS / p95 | Heavy rain FPS / p95 |
| --- | ---: | ---: |
| Graphics worker, WebGPU | 28.0 / 108.3 ms | 27.2 / 115.1 ms |
| Babylon worker, WebGL | 56.0 / 22.0 ms | 54.3 / 22.2 ms |
| Babylon main thread, WebGL fallback | 57.8 / 21.4 ms | 58.6 / 19.1 ms |

In Graphics, the last GPU timing read after each daylight sample put the
output pass at 27.3–29.9 ms clear and 24.8–25.4 ms in heavy rain. That pass
exceeded the 16.67 ms frame budget on its own in all six readings. The measurements
leave the renderer switch pending and identify the output pass for isolation.
