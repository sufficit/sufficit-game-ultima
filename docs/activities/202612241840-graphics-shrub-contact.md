# Shrubs give way in the Graphics scene

Port of the drawing half of `game-shrub-contact.js` to C# for the default renderer. The rule (`WorldShrubContact`) is
unchanged.

- `GraphicsShrubContact` draws up to six touched shrubs as posed instances of one node; the scatter hides them meanwhile.
  Untouched shrubs keep their plain instanced draw.
- A 5 x 5 grid of joints approximates the per-vertex displacement of the Babylon.js shader.
- Carrying, collecting and obstacles ask `GraphicsScatterSet.IsShown`, because a bent copy is hidden in its scatter.
- The boot print switch in the Graphics menu also controls this effect.

Not ported: the leaf vein detail of `game-shrub-material.js`.

Validation: pending. The GitHub workflow compiles it; the look and cost on a real GPU have not been seen.
