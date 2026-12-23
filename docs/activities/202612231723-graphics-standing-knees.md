# Standing knees in the Sufficit.Graphics scene

## Investigation

On 2026-12-23 the maintainer reported, with a screenshot, that the avatar stands with bent
knees in the Sufficit.Graphics scene and upright in the Babylon.js scene. Comparing
`character-skin-preview.js` with the port showed two offsets of 3 cm each:

- The hips hung from the bare floor instead of the standing height with the foot gap.
- The ankle rise was measured before the skin was lowered by the body's floor offset, so the
  foot targets sat too high.

## Changes

- `GraphicsGameScene.Jump.cs` keeps the standing height that `SolvePlayerSupport` returns.
- `GraphicsGameScene.PlayerSkin.cs` places the skin from that height. The lying fit still
  receives the bare floor.
- `GraphicsPlayerFeet.Bind` subtracts the floor offset from the ankle rise.

## Validation and delivery

- The engine project compiles with 0 errors.
- Calculated from the skin's leg lengths, the standing knee bend goes from about 51 to 26
  degrees, the value of the Babylon.js path.
- Commit `fdc3d7e`: the branch run 51393640500 and the Pages run 51397115191 completed with success.
- On 2026-12-23 at about 17:55 UTC the published site served build `fdc3d7e`, and its 4 page files and
  65 loader files matched their declared SHA-256.
- Not verified: the rendered pose on a real GPU.
