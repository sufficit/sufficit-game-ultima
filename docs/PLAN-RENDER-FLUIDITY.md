# Standard rendering fluidity

Improve the default graphics profile on integrated GPUs. Aim for sustained
60 FPS at a representative garden workload and use faster displays to test
90 FPS where the renderer can keep up.

1. Verified — Check the measured costs and implement a standard-profile
   pixel budget, adaptive scale and cheaper post-processing.
2. Verified — Validate the graphics controller, release build, and equivalent
   worker and main-thread garden workloads on the integrated GPU.
3. In progress — Publish to GitHub Pages and verify the live revision.

Acceptance requires an uncapped standard render loop, preserved quality
profiles and gameplay, measured frame cadence, and a verified Pages build.
Record the achievable frame rates and any limits of the test setup.

Next action: push the validated rendering changes and verify the Pages build.

Local validation: 49 JavaScript tests, RulesSmoke, and a Release publish
passed. Chromium WebGL 2 recognized AMD Radeon integrated graphics (RADV).
At CSS 1200 × 720 and DPR 2, the release loaded the real character, rendered
clear weather and heavy rain, and maintained a valid aspect ratio after resizing
in both renderers. During concurrent graphics work on the host, the baseline
worker measured 13.2–16.1 FPS at 2400 × 1440. The new worker measured
43.8–48.3 FPS and the main-thread renderer measured 55.4–56.9 FPS.
Retest under less contention before claiming sustained 60 FPS.
