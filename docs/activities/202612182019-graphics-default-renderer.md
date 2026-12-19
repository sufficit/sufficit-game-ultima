# Default renderer switched to Sufficit.Graphics

Recorded on 2026-12-18 in America/Sao_Paulo, at `main` `04bb9f1` plus the changes below. It belongs to
[the renderer plan](../PLAN-GRAPHICS-RENDERER.md), checkpoint 10. The decision is in
[decisions/default-renderer-graphics.md](../../decisions/default-renderer-graphics.md).

## Investigation

### Request

On 2026-12-18 the maintainer reported lighting defects in a capture (a diagonal cut across the terrain, a saturated
green light around the lanterns and heavy shadows) and, after the renderer check below, asked for the migration
("migre para o Sufficit.Graphics"). The published build `40182a1` named Babylon.js as the default renderer in its
`ultima-renderer` meta tag, so a visit without `?renderer=graphics` drew the Babylon.js scene. The address of the
capture was not recovered, so the scene that produced it is presumed, not confirmed. The cause of the defects was not
investigated: the migration makes them a comparison criterion for the Graphics scene instead.

### Findings

- The Sufficit.Graphics scene covered the plan's checkpoints 1 to 9. Its scenario status on 2026-12-04 is in
  [the handoff](202612041950-ultima-session-handoff.md): `backpack`, `world-undo`, `tunnel`, `clock`, `hud-status`,
  `character-profile`, `mobile-layout`, `local-preferences`, `guardian-turn-acceptance`, `input-devices`,
  `graphics-host` and `graphics-game` passed; `terrain-cache`, `terrain-seams`, `browser-services` and
  `shared-environment` read Babylon.js state, `camera-views` was not reconciled, and `garden` and `dialog-log` fail
  at the Guardian provider message on both renderers in the local setup.
- `index.html` loaded `game-core.js` (3,475 lines) and its thirty companion modules on every visit, the Graphics
  one included. Commit `04bb9f1` (branch `cp10-loader`) moved `game-core.js` to an on-demand load, and
  `GraphicsGameStreaming` fails when Graphics requests a legacy scene file.
- Forty-one scenario files reach the game through `BrowserTest.GameUrl()` and twelve more build their own address.
  None named the renderer: with the default switched they would all have started Graphics, without WebGPU in this
  container's Chromium.
- The game page learned that no WebGPU adapter existed only when the rendering worker reported it, after booting
  its .NET runtime (bounded by the 120 s start timeout). The exit had to be immediate to be usable.

## Changes

1. `index.html`: the `ultima-renderer` meta tag reads `graphics`.
2. `src/Browser/RendererChoice.cs`: the address rule shared by the game page and the environment page.
   `renderer=graphics` or `renderer=babylon` chooses; `render=main` and `gpu=0` keep Babylon.js, because they ask
   for what only it provides (the main thread, no WebGPU) and the addresses that carry them were written for it;
   otherwise the deployment's default applies.
3. `js/graphics-game.js`: `startHost` asks `navigator.gpu` for an adapter before it transfers the canvas. Without
   one it throws at once, and the pages' existing handler reloads onto Babylon.js with `renderer=babylon&gpu=0`.
   The probe waits four seconds at most; a slow adapter counts as present and the worker's own timeout still
   guards the start.
4. `Index.GraphicsRenderer.cs` and `EnvironmentBrowser.Graphics.cs` use the rule. The environment page follows
   the deployment's default for the first time, and releases the module it asked.
5. Browser scenarios: `GameUrl()` and the twelve addresses built by hand name the renderer the run selects
   (`ULTIMA_RENDERER`), else the former default (`BrowserTest.RendererQuery`). The Babylon.js timing
   measurement and the explicit exits name Babylon.js outright (`BabylonRenderer`). The new `renderer-default`
   scenario checks the default, both exits and the three addresses that keep Babylon.js.
6. `RulesSmoke` checks the address rule (`RendererChoiceChecks`). The Pages workflow runs the `renderer-default`
   scenario on the published artifact before each deployment (`scripts/test-renderer-default.sh`, in the
   `release-check` matrix), so a default that does not start stays undeployed.
7. Documentation: `AGENTS.md`, `README.md`, `PROJECT.md`, `ARCHITECTURE.md`, the player's guide, the plan and the
   decision record.

## Validation and delivery

Local, on 2026-12-18 in America/Sao_Paulo, against `main` `04bb9f1` plus the changes above, in a 2 GB container
shared with other services. The browser runs are Chromium with software rendering.

- `dotnet publish src/Ultima.csproj -c Release` succeeded with 0 errors, and the published `index.html` names
  `graphics` in its `ultima-renderer` meta tag.
- `node --test tests/*.test.mjs`: 44 of 44 tests passed.
- `dotnet run --project tests/RulesSmoke -c Release`: 640 checks passed and none failed, the three address-rule
  checks among them.
- `tests/WorldCollisionE2E` built with 0 warnings and 0 errors.
- Scenario `renderer-default` (`scripts/test-renderer-default.sh`, which the Pages workflow now runs) on the
  published site served from this machine: passed in 30 s. Opened without a renderer, the page asked for
  `js/graphics-worker.js` and for none of `game-core.js`, `game-worker.js` and `babylon.js`; the reload onto
  `?renderer=babylon&gpu=0` kept `live=0` and `rede=0`. The reload came 7.8 s after the page was opened when only
  the rendering worker's adapter was refused, and 5.2 s after it was opened when the page's own adapter was
  refused. `?renderer=babylon`, `gpu=0` and `render=main` started Babylon.js without a Graphics scene.

Limitations:

- The Sufficit.Graphics scene was not seen drawn. This container's Chromium has no WebGPU adapter (a minimal
  WebGPU test fails at reading its pixels), so the adapter was answered by script and only the page's choice, its
  requests and its exit were checked. The scene on WebGPU hardware is still to be validated, together with the
  lighting defects reported above.
- The scenarios that read Babylon.js state (`terrain-cache`, `terrain-seams`, `browser-services`,
  `shared-environment`, `camera-views`) were not rerun on Graphics; they name Babylon.js in their address.
- Five earlier attempts of the same run ended without a verdict (a bench site left incomplete by an interrupted
  publish, and the container's memory guard). They are not results of the change.

Delivery: published to `main` on 2026-12-18 in America/Sao_Paulo, at 23:11, as commit `eb933aa` on top of `04bb9f1`. The
Pages workflow (run 50430055763) built with ahead-of-time compilation, passed its four `release-check` jobs and
deployed at 23:24. Its `renderer-default` job ran the scenario on the built artifact in 53 s.

Check of the published build, at 23:41 on the same day, from this machine's Chromium with software rendering against
<https://sufficit.github.io/sufficit-game-ultima/>:

- `build.json` and the `ultima-build` meta tag name `eb933aa`, and the `ultima-renderer` meta tag reads `graphics`.
- `js/graphics-worker.js`, `js/graphics-game.js` and `js/game-core.js` are byte-identical (SHA-256) to the locally
  validated bench. The .NET payloads were not compared: the workflow builds them ahead of time.
- Scenario `renderer-default` on the production site: passed in 34 s. Opened without a renderer, the page asked for
  `js/graphics-worker.js` and for none of `game-core.js`, `game-worker.js` and `babylon.js`, then reloaded onto
  `?renderer=babylon&gpu=0` keeping `live=0` and `rede=0`. The reload came 15.8 s after the page was opened when only
  the rendering worker's adapter was refused, and 4.8 s when the page's own adapter was refused. `?renderer=babylon`,
  `gpu=0` and `render=main` started Babylon.js on the production site without a Graphics scene. The scenario checks
  the requests each page makes and where it navigates; it does not read the console, so page errors were not checked.
- Two earlier runs of this check from this machine did not reach the scenario (the site still served `40182a1`; the
  container's memory stayed above the scenario's start threshold). They are not results.
