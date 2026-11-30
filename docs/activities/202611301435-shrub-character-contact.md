# Character contact with garden shrubs

## Investigation

The detailed Bilberry shrub flexed in response to wind, but character poses
had no influence on the shrub. The foliage renderer already had a shared
mesh and per-instance shader attributes on both Babylon backends.

## Changes

- Track the nearest enabled character against the height and radius of
  each detailed shrub and send its local contact position and pressure
  to the instance. The renderer smooths entry and release.
- Deflect branches away from the body by up to 24 cm in local model
  space at unit scale. A stable seed varies how much parts of the canopy
  compress and changes after a new pass. Keep the planted stem bases fixed.
- Compose the contact with the existing wind and rain effects in the
  vertex shader. Keep the cheaper distant mesh and the soft foliage behavior.

## Validation and delivery

- Release terrain and game builds, RulesSmoke and 41 Node checks passed.
- Local Chrome WebGL2 main/worker and WebGPU main validated the instanced
  vertex attribute and keyboard movement through a shrub. The measured
  pressure peaked near one and returned to zero with fixed plant transforms.
- The Node regression verifies local-axis contact, vertical rejection,
  release and a different branch seed after another pass.
- [Pages run 46474411610](https://github.com/sufficit/sufficit-game-ultima/actions/runs/46474411610)
  deployed `9238e5f6a67472760b279cd4f0eb5b365b35867b`. The live WebGL2
  worker repeated the keyboard crossing and verified recovery to zero.
