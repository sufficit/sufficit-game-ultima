# Visible boot prints on the dirt path

## Investigation

The player reported missing prints on the live garden path. Comparing the
same area with the track mesh enabled and disabled showed an average change
under two 8-bit RGB levels within each projected sole. A bright material
override revealed the same geometry on the ground and isolated its low contrast.

## Changes

The contact decal uses a soil-colored boot outline with a narrow arch, distinct
heel and toe, and broken tread lines. The texture supplies the color at low
light, and the UVs put the toe on the forward side of the contact. The change
keeps the existing batches, ground depth testing, lifetime and rain fade.

## Validation and delivery

- The Release publish, RulesSmoke and all 43 JavaScript tests passed.
- Pixel comparisons inside the projected soles passed in Chromium with WebGL
  on the main thread and worker. Eight unobstructed prints per mode averaged
  24–28 levels of RGB difference, with no pixels at that threshold in the
  repeated hidden-mesh controls.
- WebGPU initialized in the local browser, but the scene captures did not
  contain usable terrain pixels. Visual verification used WebGL.
- [Production Pages build](https://github.com/sufficit/sufficit-game-ultima/actions/runs/46491630626)
  served `e4941e7`. The deployed script matched the commit. Eight visible
  prints passed the worker screenshot comparison with a mean difference of
  23.6–27.1 levels against the corresponding ground pixels.
