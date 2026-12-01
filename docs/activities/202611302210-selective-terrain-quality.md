# Selective terrain quality

## Investigation

The live Standard probe observed about 322,000 active grass triangles,
98,000 ground triangles and 125,000 shrub triangles in a garden view.
The model and miscellaneous groups together had about 127,000 triangles.
Grass was the largest individually identified group. Isolation runs
helped select a target but let adaptive resolution change, so they do
not establish independent FPS costs by mesh group.

## Changes

The C# policy keeps nearby grass and planted lawn density and advances
the distance crossfade for procedural grass. The renderer consumes the
same terrain materials, weather and world-object policies as Standard.
The new preset is opt-in and the previous profiles retain their settings.

See the [scene groups and quality rules](../../ARCHITECTURE.md#scene-groups-and-selective-quality).

## Validation and delivery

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
The public build at that point `99a5787` does not yet include Light Terrain.

With display pacing disabled, a matched 867 × 520 main-thread run with
clear camera motion improved from 104.9 to 134.2 FPS. The worker results
were lower in that run and varied in subsequent probes. The normal
browser measurements remain the basis for comparing gameplay.

An AOT run with two available CPU cores passed. Injecting eight seconds of
latency into the test's first Genius module request reproduced the same
disabled-button assertion. The full acceptance scenario passed with the
same latency and a 30-second readiness allowance. The artificial latency
was used only for diagnosis.

On the public build, the live WebGL 2 smoke run passed in the worker and
on the main thread, with clear camera movement, walking in heavy rain,
and a viewport resize. The main thread measured 60 FPS in both scenes at
1053 × 632 with p95 intervals of 18.7 and 18.8 ms. The worker measured
54.9 and 57.6 FPS at 867 × 520 with p95 intervals of 29.9 and 24.8 ms.
These are short runs on the reference GPU.

With VSync and browser frame limiting disabled, a single matched test at
867 × 520 improved main-thread clear weather from 104.9 to 134.2 FPS.
Worker throughput was lower for Light Terrain during that pass. Repeated
worker probes varied considerably, so the throughput runs did not show
a reliable benefit in both renderers. The normal browser runs are the
reference for player-facing frame rate.

The Guardian acceptance scenario passed on local Release builds with
and without .NET AOT. The initial GitHub attempt timed out waiting for
the Guardian send button.
Commit `4620c98` increases the readiness allowance while preserving the
assertions about the proposal and its receipt.

The local menu test selected Light Terrain and verified the preference
after reloading. The same test passed against the public build through
the [GitHub Pages run](https://github.com/sufficit/sufficit-game-ultima/actions/runs/46549731096).
The live build was `c2d079fbdca4f85ce528861ea8483ea7827986d5`.
