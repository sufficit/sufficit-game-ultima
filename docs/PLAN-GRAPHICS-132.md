# Graphics 1.0.132 adoption

Use the published Graphics packages in the Ultima browser and terrain
worker entry points and align the RulesSmoke dependencies. Validate
both browser paths and compare the pinned renderer packages on the
same Standard scene. Verify the live Pages build after the main push.

1. Done. Align dependencies and build matching Release fixtures.
2. Done. Run rules, browser parity and the presentation comparison.
3. In progress. Push main, verify the live build and archive this plan.

Next action: push the upgrade and confirm the deployed Pages manifest and game startup.
## Investigation

The [material core map integration](https://github.com/sufficit/sufficit-graphics/blob/39d35fa/docs/activities/202612041328-core-map-specialization.md)
published the specialization for unused texture reads. This checkpoint
adopts the published packages in Ultima and measures the actual worker.

## Changes

Pin Graphics, WebGpu, glTF and Physics to 1.0.132 in the game and
terrain worker. The RulesSmoke project uses the same core and Physics
versions.

## Validation and delivery

The AOT fixtures use the same client, assets and keyboard path.
The reference worker uses Graphics, WebGpu and glTF 1.0.123;
both workers use Physics 1.0.132. The local trace copies contain
timestamp marks and performance counters. The published packages
use their stock shaders and queue policy in both runs.

Compare the Standard garden on AMD RDNA 2 with 1280 × 720 canvas
and render targets, native Wayland, OpenGL ANGLE, explicit
hardware WebGPU flags and time fixed at 2026-11-30 12:00 UTC.
Three alternating walks per version last about 19 seconds each.
The trace correlates new canvas frames with presentation feedback.
Pipeline timings and presentation values are medians of per-run
statistics. The comparison measures the package as a whole.

| Standard worker package | Opaque p95 | Output p95 | GPU span p95 | Submitted FPS | Presented FPS | Presentation interval p95 |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| 1.0.123 | 4.12 ms | 5.07 ms | 9.66 ms | 56.47 | 55.93 | 19.23 ms |
| 1.0.132 | 3.25 ms | 5.08 ms | 8.79 ms | 56.70 | 56.22 | 19.25 ms |

The six walks covered 45.78–45.89 m apiece. The upgrade saved
0.87 ms of timed GPU work at p95, concentrated in the opaque pass.
The median cadence stayed close in both arms and below the
60 FPS target. The first reference run
had a 10 ms median browser animation callback interval. The other
runs were near 16.7 ms. Presented rates by run were 63.83, 55.93 and
55.72 FPS on the reference, and 55.82, 56.22 and 56.28 FPS on the upgrade.

Release AOT publishing, 631 RulesSmoke checks and 44 JavaScript
tests passed. Browser scenarios passed for terrain streaming on
both Graphics hosts and keyboard, touch and gamepad input in the
worker. Chromium without GPU flags started the Babylon fallback
in X11 and Wayland. The local release also passed contact-pivot
replays and Guardian tool acceptance.
