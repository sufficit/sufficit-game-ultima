# Subtle dirt impressions

## Investigation

In the player capture, the colored perimeter and tread bars appeared as
repeated painted stamps on the green-lit ground. The same shape stayed
equally strong across the whole print.

## Changes

The renderer uses four softly feathered masks in a shared atlas. The
heel and forefoot compress the earth in separate areas, and sparse
grains interrupt the perimeter. Alpha blending leaves the underlying
soil texture and illumination visible through the impression. The
ground projection, print capacity and soil-moisture fade remain in use.

## Validation and delivery

- Release publish, RulesSmoke and all 43 JavaScript tests passed.
- Chromium WebGL captures verified the result on the main thread with
  a green point light and in the worker under dim garden lighting.
  The footprint centers measured roughly 2–3 eight-bit color levels
  of average change across their bounding quads, with stronger changes
  limited to individual grains and no comparable change in the controls.
- The local browser still measured 0.0427/s dry, 0.00542/s in rain
  and 0.00601/s shortly after the rain.
- The [Pages deployment](https://github.com/sufficit/sufficit-game-ultima/actions/runs/46500975012)
  served build `6a225c5`. The deployed worker passed the pixel comparison
  with 1.9–2.4 levels of mean contrast in eight unobstructed prints.
  The measured decay was 0.0430/s dry, 0.00544/s in rain and 0.00608/s
  after the rain.
