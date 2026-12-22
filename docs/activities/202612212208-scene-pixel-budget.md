# The Sufficit.Graphics scene draws within the Standard pixel budget

## Investigation

On 2026-12-21 the maintainer reported that the game is still very slow and asked for
improvements, after pointing at the Game Loop workflow of
gamedev-skills/awesome-gamedev-agent-skills. This container has no GPU, so the frame
times below come from the repository's records, not from a new measurement.

- [The parity record](202612040310-graphics-renderer-parity.md), on the AMD Radeon RDNA 2
  integrated GPU with clear weather: Sufficit.Graphics held 56.2 FPS (p95 19.1 ms) at
  1280 × 720 and 28.0 FPS (p95 108.3 ms) at the native resolution, with the output pass
  alone at 27.3–29.9 ms. Babylon.js held 56.0 FPS in the same control. The cost follows
  the number of pixels.
- Since [the default renderer switched](202612182019-graphics-default-renderer.md)
  (commit `eb933aa`), every visit draws the Sufficit.Graphics scene. Its automatic
  resolution was the native device pixel ratio of the whole view (`graphics-game.js`).
  The Babylon.js scene caps its area at 1280 × 720 device pixels
  (`WorldFluidityBudget.PixelBudget`) and lowers it further under sustained pressure.
  The Sufficit.Graphics scene had no such rule.
- The pinned renderer, Sufficit.Graphics.WebGpu 1.0.132 (commit `4965bbc`), has a dynamic
  resolution of its own (`WebGpuViewOptions.DynamicResolution`): off on desktop GPUs and
  on for mobile GPUs at 30 frames per second. This change leaves it as it is.
- Not measured: the frame rate on the maintainer's machine. The game sends no telemetry.

Rules taken from the skills: measure before changing anything and fix the largest
measured cost (`performance-optimization`); keep each renderer inside a written budget so
the fix stays fixed; say what was not played or measured (`game-loop`, `game-development`).

## Changes

- `WorldSceneResolution.Ratio` (engine, C#): with the resolution set to automatic
  (scale 0) the scene draws at the native device pixel ratio while the view fits the
  Standard pixel budget, and at a lower ratio above it, keeping the aspect ratio. A manual
  scale stays a share of the native ratio. A missing size falls back to 1280 × 720.
- `BrowserExports.GraphicsPixelRatio` answers that rule. `js/graphics-worker.js` asks for
  it at start and on every resize. A page that sends the final ratio alone, or an engine
  without the rule (a file cached from the previous build), keeps the ratio the page sent.
- `js/graphics-game.js` sends the CSS size, the native ratio and the scene's scale instead
  of the final ratio. `LiveGraphicsSettings.ViewportScale` is 0 for the automatic
  resolution, and the environment page passes 0 too.
- The scene's statistics report the pixel ratio in use (`pixelRatio`).
- Checks: `WorldSceneResolutionChecks` in RulesSmoke (4 checks),
  `tests/graphics-worker.test.mjs` and `tests/graphics-game.test.mjs` (4 tests). The browser
  scenario `graphics-resolution` also checks that a 1920 × 1080 view keeps 1280 × 720 after
  restoring the defaults.
- Decision in [decisions/scene-pixel-budget](../../decisions/scene-pixel-budget.md). The
  [renderer plan](../PLAN-GRAPHICS-RENDERER.md), [ARCHITECTURE](../../ARCHITECTURE.md)
  and the [player guide](../USAGE-JOGO.md) describe the automatic resolution.

## Validation and delivery

- JavaScript suite in the working tree: 50 of 50 tests pass, the four new ones among them.
- `WorldSceneResolutionChecks` and the engine files of its rule were compiled with the C#
  compiler alone and run: the 4 checks pass. With the rule replaced by the former behaviour
  (the native ratio), exactly the two budget checks fail. This is not the RulesSmoke run:
  RulesSmoke compiles the whole repository.
- The four new JavaScript tests fail against the code of `main`, so they detect the former
  behaviour.
- RulesSmoke and the `dotnet publish` of the client were not run before publication: the
  container's memory limit (2 GB, with little free) killed every build on 2026-12-21. The
  first verdict is the pull request's `file-size` job, which runs RulesSmoke and the
  JavaScript suite; the Pages workflow runs both again before each deployment.
- The browser scenario `graphics-resolution` was not run: this container's Chromium has no
  WebGPU adapter, and the scenario is not part of the workflow.
- The browser scenario `graphics-resolution` was edited without a run: it was compiled
  alone with the C# compiler, which reports only the types of the test project it cannot
  see, and no syntax error.
- Not verified: the frame rate on a real GPU, and the look of a view larger than the
  budget, which the browser scales up. The maintainer plays and judges.
