# Standard rendering fluidity

## Investigation

The Standard profile rendered a high-DPI 1200 × 720 viewport at
2400 × 1440 with four-sample MSAA, bloom and sharpening. The first
integrated GPU measurements showed that shading and post-processing cost
dominated the frame budget.

## Changes

Standard uses a 1280 × 720 pixel-area budget, keeps the extra post-process
passes in the high-quality profiles, and adjusts its canvas scale in
response to sustained frame pressure. The 70% scale floor preserves grass
and avatar detail. Resizing runs before the next frame encodes draw
commands. WebGL handles WebGPU adapters with fewer than nine vertex-buffer
bindings.

## Validation and delivery

Local validation: 49 JavaScript tests, RulesSmoke, and a Release publish
passed. Chromium WebGL 2 recognized AMD Radeon integrated graphics (RADV).
At CSS 1200 × 720 and DPR 2, the release loaded the real character, rendered
clear weather and heavy rain, and maintained a valid aspect ratio after resizing
in both renderers. During concurrent graphics work on the host, the baseline
worker measured 13.2–16.1 FPS at 2400 × 1440. The new worker measured
43.8–48.3 FPS and the main-thread renderer measured 55.4–56.9 FPS.
Retest under less contention before claiming sustained 60 FPS.

With a normal Chromium window on the same host, the new worker reached
55.4–58.7 FPS and the main thread 59.0–59.5 FPS. With Chromium's frame
limiter and VSync disabled for a throughput test, the worker rendered
66.7–70.3 FPS and the main thread 103.8–115.0 FPS. Across the latter
measurements, 95th-percentile inter-frame times ranged from 14.3 to
25.9 ms. Sustained regular delivery at 90 FPS remains unverified.
The initial variant reached 45% of the starting buffer dimensions under load.

WebGPU smoke tests exposed a texture lifetime regression. Adaptive resizes
now run before the next frame encodes any draw commands. The same baseline
test also reproduced a pre-existing nine-binding mesh failure on an adapter
that supports eight vertex bindings. WebGL 2 now handles that adapter before
the canvas is bound to WebGPU. Both browser entry points passed the real
fallback check, including camera movement, rain and viewport resize.

A fixed-scale pass at DPR 2 compared 1053 × 632 through 557 × 334.
Reducing to the smallest buffer did not materially improve the normal
main-thread frame rate and visibly degraded grass and avatar edges. The
standard controller now stops at 70% of the starting dimensions and waits
for both a slow average and repeated late frames before lowering resolution.

The final local build passed 50 JavaScript tests and RulesSmoke. At the
867 × 520 lower bound, WebGL 2 measured 53.6 FPS in clear weather and
52.9 FPS while walking in heavy rain in the worker. The main thread
measured 58.7 and 59.8 FPS in the same scenarios. Both viewport resize
checks passed. Sustained 60 FPS in the worker and 90 FPS at normal refresh
remain open performance targets.

The final version was delivered to main in `df806a4`, following rendering
changes `38b1457` and `aa1d68b`. Chromium throughput with the final 70%
floor and display pacing disabled averaged 73.9–74.1 FPS in the worker
and 90.3–93.4 FPS on the main thread. P95 inter-frame times remained
18.6–24.3 ms, so the throughput results do not validate sustained 90 FPS.

Earlier Pages runs were superseded by newer commits. The
[successful Pages run](https://github.com/sufficit/sufficit-game-ultima/actions/runs/46542527736)
deployed build `99a5787`, which includes all three rendering changes.
The public index, build manifest, and versioned renderer scripts matched.
The public browser smoke test loaded the avatar, rendered both weather
scenarios, and resized in both rendering modes without page errors.

| WebGL 2 on the reference integrated GPU | Clear camera motion | Walking in heavy rain |
| --- | ---: | ---: |
| Worker | 59.4 FPS (p95 18.6 ms) | 57.7 FPS (p95 22 ms) |
| Main thread | 59 FPS (p95 20.9 ms) | 57 FPS (p95 24.6 ms) |

The [sustained FPS goals](../../ARCHITECTURE.md#rendering-performance-targets)
remain the reference for future rendering work.
