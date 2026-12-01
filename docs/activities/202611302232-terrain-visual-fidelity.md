# Terrain-only reduction with full scene resolution

## Investigation

Light Terrain shared the Standard adaptive pixel budget and disabled
hardware antialiasing and post-processing for the entire scene. At
DPR 2 an 867 × 520 render buffer made terrain and non-terrain details
look low resolution together.

## Changes

The C# frame pacing policy now assigns the adaptive whole-scene budget
only to Standard. Light Terrain keeps its grass crossfade and uses the
full-resolution hardware path with antialiasing and post-processing.
The existing software fallback still applies.

## Validation and delivery

RulesSmoke and all 43 JavaScript checks passed. In the local AOT build,
both WebGL 2 modes used 2400 × 1440 at CSS 1200 × 720 and DPR 2, then
resized to 1920 × 1080 at CSS 960 × 540. The post-process pipeline was
active. Grass triangle counts stayed at 273,925 during the clear camera
run and 246,885 while walking in heavy rain. Restoring full resolution
at DPR 2 increased GPU cost. Worker runs averaged 23.6–24.7 FPS and
main-thread runs averaged 30.6–30.8 FPS on the integrated Radeon GPU.

A clean non-AOT Release build and an AOT build both started and preserved
the native buffer. A prior reused build directory produced a Mono startup
assertion that did not reproduce from a fresh worktree.

The published build passed browser checks for the native render buffer,
the restored pipeline, grass geometry, both weather scenes and viewport
resizing in both renderers.
The live build was `53b7bb22983bcb83941f26c201b7beaac6f7ef19`. [GitHub Pages run](https://github.com/sufficit/sufficit-game-ultima/actions/runs/46552625721)

| Renderer | Clear camera movement | Walking in heavy rain |
| --- | ---: | ---: |
| main | 31.4 FPS | 32.4 FPS |
| worker | 23.1 FPS | 20.7 FPS |
