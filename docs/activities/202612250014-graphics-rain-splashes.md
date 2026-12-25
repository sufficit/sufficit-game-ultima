# Rain splashes on plants in the Graphics scene

Drops now break on the four plants nearest to the camera, within 14 m, as `createSplashes` in `game-canopy.js` does.

- `GraphicsRainSplashes.cs`: 16 fixed nodes sharing one line mesh. Contact points come from the library's
  `FoliageResponse.SampleRainContacts`, sampled once per plant model (pine crown, fern and shrub).
- Wet foliage was not ported: the library already darkens and smooths upward surfaces with the scene wetness.
  It wets in about two minutes of heavy rain, slower than the Babylon.js foliage.

## Verification

- `RulesSmoke` (`GraphicsRainSplashChecks`): threshold, range, position on the leaves and collected plants.
- Not covered: look and cost on a real GPU.
