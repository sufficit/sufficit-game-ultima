# Coily strand coverage comparison in Graphics

## Investigation

The saved coily groom (`9626cd1`) still shows speckle along the silhouette
and across parts of the crown. This experiment holds the roots, fibre
trajectories, colour, camera, lighting, weather setup and strand count
constant and changes the rasterized footprint. It uses the existing
alpha-to-coverage implementation in Sufficit.Graphics.

## Experiments

With four MSAA samples, the candidate uses double-width coily ribbons and
places their uniform material alpha at the mask cutoff. The Graphics
shader maps that point to half coverage. This preserves nominal area while
broadening the projected footprint in the main pass. The shadow pass uses
a binary mask and therefore also sees the wider geometry. A single-sample
renderer keeps the original ribbon width and opaque material.

The tip-only candidate keeps full coverage on inner coils, regrowth and the
base of the outer shafts. It ramps the ribbon width and coverage only over
the last quarter of outer shafts.

The comparison followed the original office fixture at 1280 × 800 with the
fixed dark-brown hair profile, six stationary screenshots and twenty
equally spaced poses. The motion metric aligns frames to the stable face
before sampling a small crown patch. It can include changes in perspective
and strand movement, so it is an indicator alongside visual inspection.

## Validation and delivery

| Variant | Stationary luminance change | Moving luminance change | Short GPU sample |
| --- | ---: | ---: | ---: |
| Saved groom | 13.2% | 14.9% | 95.1 ms |
| Half coverage across the full shaft | 5.2% | 7.7% | 119.9 ms |
| Partial coverage limited to outer tips | 20.9% | 22.0% | 108.1 ms |

Luminance change is the mean absolute frame-to-frame difference divided by
mean patch luminance. The comparison uses six stationary samples and twenty
moving pairs. Timings are brief samples from integrated Radeon RDNA 2, not a
performance benchmark.

Both variants were rejected. The full-shaft test made the background visible
through the groom and raised the mean crown luminance from 57.4 to 90.9 on
the 8-bit scale. The tip-only variant retained more body but produced a bright
speckled edge and increased the measured variation. Keep the saved look as
the reference for future comparisons.

A follow-up rendering experiment can estimate strand coverage from its
screen-space width and distance to the pixel. The
[AMD TressFX shader](https://github.com/GPUOpen-Effects/TressFX/blob/master/src/Shaders/TressFXRendering.hlsl)
contains a reference for this calculation. The coverage estimate should be
tested separately from a change to the hairline, pigment or lights.
