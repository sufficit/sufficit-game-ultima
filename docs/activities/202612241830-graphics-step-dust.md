# Step dust in the Graphics scene

Port of the dust half of `game-path-effects.js` to C# for the default renderer. The rules (`WorldFootsteps`) are
unchanged; the scene now passes them the real rain and wind and draws the particles they return.

- `GraphicsStepDust` keeps a fixed pool of camera-facing quads. Fading switches nodes, as the boot prints do, because
  editing a material during play was expensive on the maintainer's machine.
- The boot print switch in the Graphics menu also controls the dust.

Not ported: the saved dust settings (`setDustSettings`); this scene uses the default look.

Validation: pending. The GitHub workflow compiles it; the look and cost on a real GPU have not been seen.
