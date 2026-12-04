# Desktop presentation benchmark and parallel Pages validation

## Investigation

The Graphics 1.0.132 checkpoint found close agreement between the browser's
callback and submission rates on one backend. A later X11 probe found very
different callback rates after navigation under two window positions. Moving
the already loaded scene produced no corresponding drop. The benchmark fixes
window geometry and separates fresh navigation from a warmed scene. Its
presentation series uses the compositor's feedback for the offscreen canvas.

The [previous Pages run](https://github.com/sufficit/sufficit-game-ultima/actions/runs/47381108816)
spent 14m25s in the serial build job. The two contact replays shared one 5m27s
step, followed by a 55s Guardian step.

## Changes

- Added the [desktop benchmark](../USAGE-DESKTOP-BENCHMARK.md), which exercises
  three fresh browser contexts with fixed viewport, scene and warm-up.
- Reused one AOT release site in three independent browser jobs: contact on
  the main thread, contact on the worker, and Guardian tool acceptance.
  Pages packaging requires the build and all three results. The contact script
  still runs both modes by default when invoked directly.

## Validation and delivery

- The C# rules, 44 JavaScript unit checks, release publish, actionlint,
  and the two individual contact replays and Guardian replay passed locally.
- Chrome 158, AMD RDNA-2, XWayland, fixed position on the 59.96 Hz output:
  startup reached the ready marker in 1.21–1.29s over three trials on the
  locally served Graphics 1.0.132 release. The steady phase measured
  97.69–99.54 browser callbacks/s and 58.92–59.69 canvas presentations/s.
  Presentation interval p95 was 19.91–21.65ms. The figures are a baseline
  for this test setup. The compositor provides the presentation evidence.
- [Pages workflow](https://github.com/sufficit/sufficit-game-ultima/actions/runs/47395306659)
  validated the implementation commit
  `ac38d2f3d6e0758e0f7b27c4092e1e3d29739bcc`. The matrix jobs overlapped
  and finished in 3m55s from the first job start to the last completion.
  The previous serial browser steps totalled 6m22s. From build start to
  Pages package completion, the observed time was 13m52s versus 14m25s in
  the previous run. These timings are one observed pair of GitHub-hosted runs.
- The [live GitHub Pages site](https://sufficit.github.io/sufficit-game-ultima/)
  returned the implementation revision. The browser smoke initialized Graphics
  in the worker on AMD WebGPU and moved the player 1.19 world units, with no
  reported page or GPU errors.
