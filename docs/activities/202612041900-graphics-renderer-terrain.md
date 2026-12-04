# Game rendering with Sufficit.Graphics: terrain streaming, ground and light calibration

Delivered slices of checkpoint 3 of [the renderer plan](../PLAN-GRAPHICS-RENDERER.md), recorded between 2026-11-30 and
2026-12-02 and moved here on 2026-12-04 with their measurements and limitations as written when each slice landed. The
checkpoint stays open in the plan for what is listed there as not yet done.

- Streaming done: the scene keeps the 5 by 5 window around the player
  (`TerrainSurface.Chunk`, as the Babylon.js game), builds the nearest
  missing chunk once per frame, drops chunks two chunks outside the
  window (removing the node lets the library release the buffers) and
  registers each chunk with `RememberChunkMesh`/`ForgetChunkMesh`, so the
  camera trace follows the rendered ground.
- Ground palette done: each chunk gets the engine palette
  (`RasterizePalette`, 128 texels plus a 4 texel gutter) as base colour.
  The library uploads encoded images only, so `TerrainPng` encodes it;
  V is mirrored to match the Babylon.js `invertY` upload, and the path
  texture lines up with the path trench.
- The `graphics-game` scenario walks 40 m and checks that the window
  follows (25 chunks at start, 30 after crossing an edge), in the worker
  and on the main thread; it passed locally on the real GPU (AOT build).
  With the palette the scene draws in 4.7 to 4.9 GPU ms.
- Seen in the capture: the background shows the environment map with a
  ground disc above the horizon instead of a sky; that belongs to
  checkpoint 6.
- Detail ground done: `js/graphics-ground-tiles.js` lets the browser
  decode the grass and dirt WebP tiles (64 texels per 4 m, as the
  Babylon.js game) in the worker or on the page, and
  `TerrainGroundComposer` composes each chunk as the Babylon.js canvas
  does: the palette scaled to 512 texels plus a 16 texel gutter with
  bilinear filtering, each tile repeated over it and blended by its
  palette mask. The window is rebuilt once the tiles arrive; until then
  the palette ground shows. `graphics-game` and `graphics-timing` passed
  on the AOT build (GPU about 5 ms).
- The chunks come from the engine's shared surface (`BrowserExports.Build`),
  the same one the player height and collision use, so world sculpts,
  carves and tunnels set on the engine reach the Graphics ground too.
- Live world: `LiveGame` now draws through an `IWorldView` (`JsWorldView` for the Babylon.js game,
  `GraphicsWorldView` for this scene). `/graphics-game` joins the live session; the surface edits of each map go to
  the engine journal (`GraphicsGameScene.ApplyEdits`, posted to the worker in worker mode) and the touched chunks
  rebuild from the edited surface. `graphics-game` with a loopback server checks that another player's sculpt
  reaches the scene, in the worker and on the main thread; `world-undo`, `browser-services`, `shared-environment`
  and `backpack` passed with the refactored session.
