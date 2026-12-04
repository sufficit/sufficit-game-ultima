# Reusing directional shadow samples in daytime fog

## Investigation

The [daytime output pass experiment](202612040430-daytime-output-pass.md)
identified cascaded sun shadow lookups inside the 32-step fog
integration as the largest GPU cost. Its best prototype combined
directional scattering computed once per ray with a four-tap
reformulation of the original nine-tap filter. That prototype is
the performance control for this experiment.

## Changes

- Use the distance already known for each integration sample to choose
  the shadow cascade and calculate its blend band. The shadow receiver
  and surface shadow shader remain the same.
- Sum the constant component as `constantLight * (1 - transmittance)`.
  This is the telescoping sum of its original per-step weights.
  Accumulate the sun's weighted visibility as a scalar and apply its
  color once. Keep per-step evaluation for local lights.
- Evaluate sun visibility at every fourth integration sample and at
  the final sample, interpolating inside each four-step group. This
  keeps the 32 integration positions and the density skip. Compare the
  four-tap filter and one bilinear comparison at each shadow lookup.
  Shadow interpolation and the one-tap filter are approximations.
  They can miss or soften narrow occluders.

The variants run in the staged Release AOT Ultima worker with
Sufficit.Graphics 1.0.123. No variant changes the production package or
the application's renderer settings.

## Validation and delivery

The fixed daytime garden uses headless Chromium on AMD RDNA 2 at
1280 × 720 and 2026-11-30 12:00 UTC. Each row reports the median of
three per-run GPU percentiles after warm-up. GPU span covers the
interval from the first timed pass to the last and excludes CPU
and compositor time. The frame budget is 16.67 ms.

| Daytime variant, 32 integration steps | Output p50 / p95 | GPU span p50 / p95 |
| --- | ---: | ---: |
| Previous prototype, full shadow sampling | 22.04 / 22.17 ms | 29.06 / 29.31 ms |
| Ray-distance cascade selection and scalar accumulation | 19.24 / 19.36 ms | 26.28 / 26.63 ms |
| Scalar accumulation and four-tap shadow lookups every fourth step | 9.19 / 9.34 ms | 16.23 / 17.13 ms |
| Scalar accumulation and one-tap shadow lookups every fourth step | 7.61 / 7.95 ms | 14.80 / 16.74 ms |

The fastest variant reduced the median timed GPU span by 49% in
clear weather. Its p95 still exceeded the 16.67 ms target, before
accounting for CPU and compositor work.

For image checks, the original pinned shader and each variant drew
into separate targets from the same rendered frame and uniforms.
Each variant and weather combination contributed three stationary
and six moving-camera frames. The table gives the largest absolute
8-bit RGB channel difference observed in any pixel and the largest
number of pixels in a single frame differing by more than one level.

| Weather | Variant | Maximum channel difference | Most pixels differing by more than one level |
| --- | --- | ---: | ---: |
| Clear | Scalar accumulation, full shadow sampling | 1 | 0 |
| Clear | Four-tap reuse | 4 | 1,658 |
| Clear | One-tap reuse | 6 | 1,709 |
| Heavy rain | Four-tap reuse | 3 | 345 |
| Heavy rain | One-tap reuse | 4 | 956 |
| Fog | Four-tap reuse | 7 | 3,727 |
| Fog | One-tap reuse | 8 | 4,900 |

These comparisons cover one outdoor scene on one GPU. They do not
establish accuracy around thin indoor beams, other shadow maps, or
other hardware. The scalar variant retained the sampled image to
within one level in all tested clear frames.

The one-tap reuse variant also ran for three timing windows per
weather. The GPU span was 14.70 / 15.21 ms (p50 / p95) in heavy rain
and 14.61 / 15.24 ms with fog. These measurements do not change the
clear-day p95 or provide compositor headroom for the full game.

The prototype remains local. Preserve the pinned game renderer until
a candidate meets the clear-day budget with margin and is checked
against narrow and moving shadow edges. The scalar integration variant
is independently measurable and does not reuse visibility samples.
