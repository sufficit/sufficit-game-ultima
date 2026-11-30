# Network recovery during startup

## Investigation

A browser network change interrupted the model catalog and the dynamic room
presence import. The catalog immediately fell back to markers and the rejected
interop promise interrupted the first Blazor render callback. The WebGPU
adapter message was followed by a working WebGL2 fallback. A separate Babylon
hierarchy warning came from adopting the skin root before adding its container.

## Changes

- Retry transient model catalog and package download failures three times. Keep
  hash verification and the existing marker fallback for a persistent failure.
- Initialize optional presence in the background. Retry with a fresh module URL
  and a bounded backoff so a failed import cannot block the game interface.
- Insert the skin container before parenting its root to the character rig.

## Validation and delivery

- Release publish, RulesSmoke and the JavaScript suite passed.
- Injected browser transport failures into the catalog, pine package and room
  module in both local and published builds. Both renderer modes kept the panel
  usable, recovered all six models with no markers, entered a simulated
  signaling room and loaded the skin without the Babylon hierarchy warning.
- A published test with a permanent catalog 404 made one request and rendered
  six fallback markers while the panel remained usable.
- Verified commit `975d0b0` live. [Pages run](https://github.com/sufficit/sufficit-game-ultima/actions/runs/46434508174).
