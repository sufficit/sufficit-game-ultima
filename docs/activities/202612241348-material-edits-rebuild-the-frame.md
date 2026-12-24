# Fading boot prints rebuilt the whole frame

## Investigation

On 2026-12-24 at 13:39 UTC the player measured `a0ab0a1` on a GTX 1050 Ti: 3.9 fps, C# 225.0 ms, GPU 17.5 ms. The
previous measurement, with `e4282df`, was 60 fps. Boot prints faded by editing their material about 14 times a second.
In Sufficit.Graphics any material edit rebuilds the part table and invalidates every cached shadow map.

A native benchmark of the frame builder (2,000 trees, desktop .NET, not WebAssembly) gave a median of 2.2-2.6 ms for a
still scene and 10-17 ms with one material edited per frame. Moving or hiding a node cost the same as a still scene, and
384 hidden nodes added no measurable cost.

## Changes

- Boot prints use eight fixed opacity levels. Fading switches node visibility and never edits a material or mesh.
- Hair wetness reaches the materials in eighths; it edited them on every frame while hair soaked or dried.
- `GraphicsFootprintChecks` fails if printing or fading edits the node list, a mesh or a material colour.

## Limits

- The player's frame rate with this fix has not been measured.
- The hair change has no automated check of its own.
