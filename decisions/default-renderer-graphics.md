# Sufficit.Graphics is the default renderer; Babylon.js stays as the exit

## Context

The game kept two renderers: Babylon.js as the default and the Sufficit.Graphics
scene behind `?renderer=graphics` ([renderer plan](../docs/PLAN-GRAPHICS-RENDERER.md),
checkpoints 1 to 9). The Babylon.js scene loads most of the remaining JavaScript on
every visit, and the user reported lighting defects in it. On 2026-12-18 the
maintainer asked for the migration ("migre para o Sufficit.Graphics").
[Page](../src/Pages/Index.GraphicsRenderer.cs) · [Scene bridge](../src/wwwroot/js/graphics-game.js)

## Decision

1. The deployment's default renderer is Sufficit.Graphics: the `ultima-renderer`
   meta tag of [index.html](../src/wwwroot/index.html) reads `graphics`.
2. The game page and the environment page read the same rule (`RendererChoice`):
   `?renderer=graphics` or `?renderer=babylon` chooses; `render=main` and `gpu=0`
   keep Babylon.js, because they ask for what only it provides (the main thread,
   no WebGPU) and the addresses that carry them were written for it; otherwise
   the deployment's default applies.
3. Babylon.js remains as the exit. Without a WebGPU adapter on the page the
   Graphics start fails before the canvas is transferred; when the scene cannot
   start in the worker it reports the failure. In both cases the page reloads
   once with `renderer=babylon&gpu=0` and keeps the other options.
4. The Babylon.js scene core (`game-core.js`) is loaded only when Babylon.js
   starts, on the main thread or in the worker.
5. Browser scenarios name the renderer in the address. The addresses built by hand use the
   renderer the run selects (`ULTIMA_RENDERER`), else the former default (`RendererQuery`);
   the scenes that measure Babylon.js and the explicit exits name it outright
   (`BabylonRenderer`). The suite keeps its verdicts, and a Graphics run stays possible.

## Consequences

- A browser with WebGPU no longer downloads or parses the Babylon.js scene.
- The Pages workflow runs the `renderer-default` scenario on the published artifact before each
  deployment; a default that does not start, or a broken exit, keeps the previous deployment.
- A browser without WebGPU still plays, through Babylon.js and WebGL, after one
  reload. Removing Babylon.js (the second half of checkpoint 10) turns that into
  the library's message: it waits for the scenarios that read Babylon.js state to
  pass on Graphics, and for the maintainer's decision.
- Graphics does not draw everything Babylon.js draws yet (the renderer plan's open
  checkpoints); the exit keeps those cases playable.
