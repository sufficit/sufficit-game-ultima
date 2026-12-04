# Thin directional shadows in volumetric fog

## Investigation

The [outdoor shadow sampling experiment](202612040439-fog-shadow-sampling.md)
reduced fog cost by reusing directional visibility every fourth
integration step. This follow-up tests thin, moving shadows and checks
timing variation. It keeps the original pinned shader as the pixel
reference and the previous prototype as the timing control.

## Changes

- Register a synthetic 5.5 m wide slat fixture through the game's GLB
  workshop and placement path. The fixture uses horizontal slats
  2.5–7.5 cm thick and vertical fins 3.2–15 cm wide. It enters the
  regular light-space shadow passes. Verify its bounds before capture.
- Render the reference and candidate from identical HDR, depth,
  shadow and uniform inputs in each observed frame. Compare three
  stationary frames and six frames after translations of 3.5–28 cm
  and controlled camera turns. Use the garden's fog weather and the
  fixed world date 2026-11-30 at 12:00 UTC.
- Try geometric recurrence of fog density on rays above ground,
  falling back to the original evaluation for rays crossing ground.
  Separately replace the loop over ordered cascade splits with three
  bounded comparisons. Keep 32 fog integration positions.

## Validation and delivery

The tests used headless Chromium on AMD RDNA 2, 1280 × 720, the staged
Release AOT Ultima worker and Sufficit.Graphics 1.0.123. Timing used
the clear-weather garden without the slat fixture. Each row reports
the median of three run percentiles. The GPU span excludes CPU and
compositor time.

| Candidate or control | GPU p50 | GPU p95 |
| --- | ---: | ---: |
| One tap per lookup, fixed camera | 14.71 ms | 15.15 ms |
| One tap with density recurrence, fixed camera | 15.51 ms | 16.12 ms |
| Four taps per lookup, fixed camera | 16.11 ms | 16.50 ms |
| Four taps with bounded cascade comparisons, fixed camera | 16.09 ms | 16.33 ms |
| Four taps with bounded cascade comparisons, moving camera | 16.14 ms | 16.51 ms |

The density recurrence was slower than its one-tap control. The
bounded cascade comparisons reduced fixed-camera p95 by 0.17 ms in
this run. The older one-tap p95 was 16.74 ms in the previous replay
and 15.15 ms in the new control, so differences of this size need
comparison within the matched runs. The four-tap motion run stayed
just below the 16.67 ms GPU budget and the reported median renderer
rate was 58.04 FPS. It leaves little frame-time margin.

The following are maxima over the paired 1280 × 720 captures. A pixel
counts in the last column when any RGB channel differs by more than
eight 8-bit levels. The counts are from one frame, not summed.

| Candidate | Largest stationary delta | Largest moving delta | Most moving pixels above eight |
| --- | ---: | ---: | ---: |
| Full shadow sampling with scalar accumulation | 1 | 1 | 0 |
| One-tap sparse lookup | 8 | 15 | 83 |
| Four-tap sparse lookup | 7 | 8 | 0 |
| Four-tap sparse lookup with bounded cascade comparisons | 8 | 8 | 0 |

The thin-occluder fixture exposed a larger local error with one-tap
reuse than the earlier outdoor weather tests. Four taps kept the
moving-shadow error at or below eight levels in this sequence.
Retain the four-tap candidate for further integration testing.
The tested optimization remains local. The game continues to use
the pinned renderer.
