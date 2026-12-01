# Selective terrain quality

Provide a terrain-focused graphics option while preserving authored models,
world objects and gameplay geometry. Follow the sustained FPS goals in
[the architecture](../ARCHITECTURE.md#rendering-performance-targets).

1. Verified — Classify scene costs and measure the garden on the reference GPU.
2. Verified — Implement the selected terrain quality rules in C# and connect the renderer.
3. Verified — Validate the Release build and both browser renderers.
4. Blocked — The Pages integration check times out waiting for the Guardian send button.

Next action: resolve the Guardian readiness timeout in GitHub Actions and verify the public preset.

The live Standard probe observed about 322,000 active grass triangles,
98,000 ground triangles and 125,000 shrub triangles in a garden view.
The model and miscellaneous groups together had about 127,000 triangles.
Grass was the largest individually identified group. Isolation runs
helped select a target but let adaptive resolution change, so they do
not establish independent FPS costs by mesh group.

The C# policy keeps nearby grass and planted lawn density and advances
the distance crossfade for procedural grass. The renderer consumes the
same terrain materials, weather and world-object policies as Standard.
The new preset is opt-in and the previous profiles retain their settings.

The Release build and model catalog loaded in both browser renderers on
Radeon integrated graphics, Chromium WebGL 2, CSS 1200 × 720 at DPR 2.
The selected preset survived resizing and had no observed page exceptions.
RulesSmoke, the JavaScript suite and the WorldCollisionE2E build passed.
Worker footage at 867 × 520 compared 321,595 to 273,925 active grass
triangles during clear camera motion and 282,960 to 246,885 while walking
in heavy rain. Ground triangles matched within each scenario.
With normal display pacing, worker FPS moved from 58.0 to 59.3 and from
57.7 to 58.9. Main-thread FPS remained around 59–60 in both presets.

The preset is on main in `3ba0471`. The local menu test verified that it
stays active after reload. The isolated Guardian scenario also passed
against both local Release builds, with and without AOT.

Both attempts of the [Pages workflow](https://github.com/sufficit/sufficit-game-ultima/actions/runs/46546109693)
compiled the site and timed out waiting for the Guardian send button.
The existing public build `99a5787` does not yet include Light Terrain.

With display pacing disabled, a matched 867 × 520 main-thread run with
clear camera motion improved from 104.9 to 134.2 FPS. The worker results
were lower in that run and varied in subsequent probes. The normal
browser measurements remain the basis for comparing gameplay.
