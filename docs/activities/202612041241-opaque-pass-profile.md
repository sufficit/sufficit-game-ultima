# Standard opaque pass profile

## Investigation

The [fog filter comparison](202612041218-fog-tap-budget.md)
left a 4.52 ms opaque pass p95 in the Standard 1280 × 720
daylight garden. This experiment profiles that pass without
changing the tested four-step fog shader.

## Changes

- Instrument the staged Release AOT WebGPU renderer with Graphics
  1.0.123. Classify grass and terrain by their material uniform
  signatures and distinguish other solid draws from draws held in
  place for order tests. Count draw entries, instances, submitted
  indices and state changes. Transparent draws occur in the same
  pass when an opaque scene copy is unnecessary.
- Temporarily omit each geometry group from the main pass to
  estimate the cost of rendering that group with the others
  present. Keep shadow passes, the camera and scene resources
  intact. Omission deltas include interactions with depth and
  blending and cannot be added.
- Move terrain before or after the other eligible solid draws.
  Preserve the slots and order of blended, masked, indirect and
  other excluded draws.
- Reuse the separable four-comparison form of the nine-comparison
  filter for surface directional shadows. Keep the original filter
  for a shadow step other than one texel. Use the same geometry,
  shadow maps, surface receiver positions, projection, cascade blend, local
  shadows and fog integration.

## Validation and delivery

Fixed-camera GPU timing uses headless Chromium on AMD RDNA 2
with the garden fixed at 2026-11-30 12:00 UTC. The tables report
medians of three per-run percentiles of the Standard 1280 × 720
output. GPU span covers the first through last timed passes;
it excludes CPU and compositor time.

The control recorded 449 draw entries. Only six draw terrain
(147,456 submitted indices), 16 draw grass (124,245), and 30
are other eligible solids (31,416). The 397 fixed entries are
396 blended and one masked. These counters measure issued
geometry, then GPU timestamp changes after omission measure
the interaction with the rest of the pass.

| Fixed-camera case | Draws | Opaque p50 / p95 | GPU span p95 |
| --- | ---: | ---: | ---: |
| Original sequence | 449 | 4.44 / 4.52 ms | 16.60 ms |
| Terrain first within eligible solids | 449 | 4.48 / 4.53 ms | 16.53 ms |
| Terrain last within eligible solids | 449 | 4.27 / 4.36 ms | 16.74 ms |
| Omit terrain | 443 | 1.73 / 1.84 ms | 12.68 ms |
| Omit grass | 433 | 4.21 / 4.39 ms | 16.12 ms |
| Omit other eligible solids | 419 | 4.23 / 4.41 ms | 16.25 ms |

Omitting six terrain draws had a much larger effect than omitting
the grass or other eligible solids. Drawing terrain last recovered
0.16 ms in opaque p95, with no measured GPU span savings
in these runs. Its per-run opaque p95 values range from 4.28 to
4.91 ms.

Paired comparisons render the original and candidate main draw
lists from the same frame packet and shadow inputs into independent
HDR and depth attachments. The worker compares every pixel in
linear HDR before bloom, fog and tone mapping. Each configuration
includes five stationary samples and eight samples with walking
and camera turns.

| Candidate and weather | Paired frames | Max pixels with an HDR color difference | Max pixels with a depth difference | Largest HDR channel difference |
| --- | ---: | ---: | ---: | ---: |
| Terrain first, clear | 13 | 0 | 0 | 0 |
| Terrain last, clear | 13 | 0 | 0 | 0 |
| Four comparisons, clear | 13 | 5,015 | 0 | 0.000977 |
| Four comparisons, heavy rain | 13 | 2,259 | 0 | 0.000244 |

No sampled pixel exceeded a difference of 1/255 in linear HDR
units. This threshold is evaluated before tone mapping.

A second interleaved timing matrix checks the surface filter and
the cost of the draws held fixed in the reordering experiment.

| Fixed-camera case | Draws | Opaque p50 / p95 | GPU span p95 |
| --- | ---: | ---: | ---: |
| Nine-comparison control | 449 | 4.42 / 4.48 ms | 16.47 ms |
| Four weighted comparisons | 449 | 4.67 / 4.74 ms | 16.97 ms |
| Omit 396 blended draws and one masked draw | 52 | 3.32 / 3.44 ms | 15.92 ms |

The four-comparison form increased opaque p95 by 0.27 ms and GPU
span p95 by 0.50 ms on this adapter. Keep the surface shadow
filter and draw order used by the control. Profile material
texture reads and terrain shading before changing shadow quality.
Some core texture reads run even when the material does not
provide the corresponding map.

Validation includes 27 timing windows, 52 same-frame HDR and depth
comparisons and 44 passing JavaScript tests. These diagnostics
use a local staging copy. Stock hardware WebGPU and sustained
compositor performance remain open in the parent renderer plan.
