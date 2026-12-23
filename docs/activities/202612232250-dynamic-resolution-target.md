# Dynamic resolution: a 40 fps target

## Investigation

After the [fog change](202612232159-output-pass-fog-steps.md) the player's Intel gen-9 GPU reported, on 2026-12-23
22:46 UTC: 31.5 fps (page 35.2); C# 2.3, encode 1.2, GPU 28.2 ms (output 17.6, opaque 10.2, bloom 0.4); view
1536x730, device ratio 1.3, drawn at 0.6; 612 draws, 25 chunks, shadows off.

The library shrinks the scene only while frames take 15% longer than the target (`RenderScale`). With the 33.3 ms
target, a GPU that reaches about 32 fps is within tolerance, so the scale stops there with room left to shrink.

The library's `RenderScale` was run against a simple model of that GPU (3 ms fixed, the rest proportional to the
pixels, 5% noise, 60 Hz display), with a slow, a fast and again a slow phase:

| Target / step | Slow phase | Fast phase |
|---|---|---|
| 30 fps / 0.125 (before) | scale 0.625, 32 fps | returns to scale 1 |
| 40 fps / 0.125 | scale 0.5, 48 fps | stays at 0.5 |
| 40 fps / 0.0625 (chosen) | scale 0.563, 39 fps | returns to scale 1 |
| 45 fps / 0.0625 | scale 0.5, 48 fps | stays at 0.5 |

On a 60 Hz display the larger step and the 45 fps target never recover the sharpness in this model.

## Changes

- `GraphicsGameScene.OptionsFor`: `TargetFrameTime` 1000/40 ms and `Step` 0.0625. The floors are unchanged.

The gain comes from drawing fewer pixels: the image is a little softer on slow GPUs. The cost per pixel of the output
and opaque passes is unchanged.

## Validation and delivery

The figures in the table are simulated. The real gain needs a new measurement on the player's machine.

Delivered in `4351852`. Pages run 51457192021 completed with success in every job. On 2026-12-23 23:04 UTC the live site
served build `4351852` with the graphics renderer, and the 4 page files and 65 loader files matched their declared hashes.
The frame rate on the player's GPU with this build is still to be measured.
