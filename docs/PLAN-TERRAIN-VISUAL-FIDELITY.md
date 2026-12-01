# Terrain-only reduction with full scene resolution

1. Verified — Identify the global resolution and antialiasing inherited by Light Terrain.
2. Verified — Separate the C# profile policies and verify full resolution and terrain LOD in both renderers.
3. In progress — Deliver and verify the public build.

Next action: verify the corrected profile on GitHub Pages.

The C# frame pacing policy now assigns the adaptive whole-scene budget
only to Standard. Light Terrain keeps its grass crossfade and uses the
full-resolution hardware path with antialiasing and post-processing.
The existing software fallback still applies.

RulesSmoke and all 43 JavaScript checks passed. In the local AOT build,
both WebGL 2 modes used 2400 × 1440 at CSS 1200 × 720 and DPR 2, then
resized to 1920 × 1080 at CSS 960 × 540. The post-process pipeline was
active. Grass triangle counts stayed at 273,925 during the clear camera
run and 246,885 while walking in heavy rain. Restoring full resolution
at DPR 2 increased GPU cost. Worker runs averaged 23.6–24.7 FPS and
main-thread runs averaged 30.6–30.8 FPS on the integrated Radeon GPU.
