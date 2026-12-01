# Standard rendering fluidity

Improve the default graphics profile on integrated GPUs. Aim for sustained
60 FPS at a representative garden workload and use faster displays to test
90 FPS where the renderer can keep up.

1. Verified — Check the measured costs and implement a standard-profile
   pixel budget, adaptive scale and cheaper post-processing.
2. Verified — Validate the graphics controller, release build, and equivalent
   worker and main-thread garden workloads on the integrated GPU.
3. Blocked — Concurrent pushes have superseded the Pages builds before deployment.

Acceptance requires an uncapped standard render loop, preserved quality
profiles and gameplay, measured frame cadence, and a verified Pages build.
Record the achievable frame rates and any limits of the test setup.

Next action: verify the GitHub Pages build that includes the final quality floor.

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

The [Pages run for df806a4](https://github.com/sufficit/sufficit-game-ultima/actions/runs/46541717680)
was superseded by [a descendant run](https://github.com/sufficit/sufficit-game-ultima/actions/runs/46541918019)
with the fluidity changes intact. The rollout remains open until the published
revision and the running application are verified.

The descendant build completed the source checks and terrain compilation,
then another main push superseded it during the Blazor build. Its
[successor](https://github.com/sufficit/sufficit-game-ultima/actions/runs/46542527736)
still contains the rendering changes. The public site was still serving
`47f2d7b` at the last check. The local Release preview served both the
adaptive budget and the deferred-resize fix.
