# WebGL fallback for the model preview

## Investigation

A browser at `/graphics/` reported that it could not find a WebGPU
adapter. The preview showed an unavailable panel and left its model area
empty, even on a device capable of rendering the main game in WebGL.

## Changes

Blazor switches the preview to Babylon.js WebGL when Sufficit Graphics
reports an unavailable adapter. Both paths receive assets verified against
the same game catalog. WebGL reuses the pinned engine and glTF loader,
frames the selected model, and releases its canvas, engine and observer
when the user leaves the route. The page reports a clear error if both
renderers are unavailable.

## Validation and delivery

- Release publish, RulesSmoke, and all 16 JavaScript tests passed locally.
- Chromium rendered all three models in both modes. With
  `navigator.gpu.requestAdapter()` returning null, the WebGL preview
  rendered each selected model, orbited and zoomed, rejected altered GLB
  bytes, and returned to the game. With both APIs unavailable, the preview
  showed the error message.
- [GitHub Pages](https://github.com/sufficit/sufficit-game-ultima/actions/runs/46322935368)
  served build `2d17ec8c3ad6929d4c73d0a110328096b39b8eb0`. The browser checks passed against that deployment.
