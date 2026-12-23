# Ground orientation in the Sufficit.Graphics scene

## Investigation

The port kept the V mirror that Babylon.js needs for its flipped canvas upload (`invertY`).
Sufficit.Graphics uploads the first image row at V 0, the chunk's smallest Z, so the ground
colours of every chunk were mirrored along Z and did not meet at the north borders.

## Changes

- `GraphicsGameScene.Terrain.cs` samples the chunk texture without mirroring V.

## Validation and delivery

- The `terrain-seams` scenario passed in the Graphics scene with this same transform (run
  51411486221, test branch commit `8a9c76b`): colour difference of 4.5e-05 on the east border
  and 3.9e-05 on the north border, before and after an excavation.
- That run used an emulated WebGPU adapter and drew into a plain texture instead of the canvas.
- Not verified: the ground on a real GPU.
