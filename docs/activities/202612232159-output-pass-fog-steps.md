# Output pass: fewer fog steps

## Investigation

The player reported the Sufficit.Graphics scene as unusably slow even at the lowest resolution. The on-screen
timing panel (`?gpuTiming=1`, commit 8ba665a) gave the first measurement on that machine, 2026-12-23 21:57 UTC:

| Figure | Value |
|---|---|
| GPU | Intel gen-9 |
| Frame rate | 27.5 (page 30.0) |
| C# / encode / GPU per frame | 2.4 / 1.1 / 34.1 ms |
| GPU passes | output 26.4, opaque 7.6, bloom 0.1 ms |
| View | 1536x730 CSS pixels, device ratio 1.3, drawn at 0.4 |
| Scene | 762 draws, 30 chunks, shadows off |

The limit is the GPU, and the output pass takes 77% of its time. C# and command encoding are not the cause.
That pass marches the volumetric fog for every pixel; `FogSteps` was left at the library default of 32, and each
step also looks up the clustered local lights. That the fog march dominates the pass is inferred from the shader
source; the panel does not split the pass.

## Changes

- `GraphicsGameScene.OptionsFor` sets `FogSteps = 8`, the lowest value the library accepts. The game's fog is nearly
  uniform with height (`FogHeightFalloff = 1000`), so the integral needs few steps. Light halos in the fog around
  lanterns are sampled more coarsely and may look grainier.

## Validation and delivery

No WebGPU device is available in the development container: the gain and the look need a new measurement on the
player's machine.

Delivery: commit 88cdde8 on `main`. Pages run 51448057334 completed with success in every job (file-size, build, the
five release checks, package-pages and deploy). The published site was checked on 2026-12-23 22:16 UTC: `build.json`
reports 88cdde8, and the 4 page files and 65 loader files were served with their declared hashes. The effect on the
frame time is still unmeasured.
