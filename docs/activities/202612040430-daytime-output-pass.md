# Daytime Graphics output pass on desktop

## Investigation

The [renderer parity replay](202612040310-graphics-renderer-parity.md)
found that the daytime output pass alone could exceed 16.67 ms. This
follow-up holds the garden camera and world time fixed at
2026-11-30 12:00 UTC and keeps the HDR target and canvas at 1280 × 720,
DPR 1. It uses the local Release AOT Graphics worker with
Sufficit.Graphics 1.0.123, headless Chromium and AMD RDNA 2 hardware.
The staged host suppresses its normal clock update so it cannot
overwrite the requested time. The recorded lighting probe was identical
in the trials.

## Changes

The browser fixture collects WebGPU timestamp pairs from the existing
pass instrumentation. Test variants change only the destination or
selected output-shader work. Offscreen output uses the same format
and dimensions and retains the canvas acquisition. The no-fog and
no-fog-shadow controls bypass their respective computations. The
eight-step shader leaves the integration range and frame resolution
intact. The 32-step hoisted variant adapts the [upstream directional
scattering change](https://github.com/sufficit/sufficit-graphics/commit/b632d6f)
to the pinned shader without replacing the rest of the library.

The paired filter combines the overlapping weights of the nine
bilinear comparison samples into four. For a fractional texel
coordinate f, the four one-dimensional weights are
(1 - f, 1, 1, f). Joining adjacent weights in pairs gives the
interpolation coordinate and total weight for each sample. Keep
the existing comparison bias, cascade cross-fade, and a fallback
to nine samples when the tap spacing differs from one texel. The
change applies to the output module only. It keeps 32 ray steps and
does not modify the surface shadow shader.

## Validation and delivery

Each row reports the median of three per-run percentiles. Runs use
a matched viewport and 2.6-second capture window after warm-up.
GPU span measures the time between the first timed pass start and
the last timed pass end. It excludes CPU work and compositor time.

| Output variant | Output p50 / p95 | GPU span p50 / p95 |
| --- | ---: | ---: |
| Pinned reference | 26.18 / 26.22 ms | 33.15 / 33.55 ms |
| Same shader targeting an offscreen texture | 26.13 / 26.28 ms | 33.15 / 33.71 ms |
| Fog bypassed | 0.61 / 0.63 ms | 7.80 / 8.29 ms |
| Directional shadow lookup bypassed in fog | 8.76 / 8.76 ms | 15.84 / 16.15 ms |
| Eight fog steps | 9.48 / 9.57 ms | 16.49 / 17.03 ms |
| Directional scattering moved out of the loop | 24.93 / 25.03 ms | 32.11 / 32.66 ms |
| Four-sample paired shadow filter | 25.27 / 25.33 ms | 32.29 / 32.77 ms |
| Hoisted scattering and paired filter | 22.03 / 22.17 ms | 28.98 / 29.56 ms |

Switching the destination reduced the median output duration by 0.05 ms.
Bypassing the directional shadow lookup in the fog loop reduced it by
17.42 ms. The daytime cost comes primarily from evaluating cascaded sun
shadows repeatedly along each fog ray.

An arithmetic check compared the two PCF kernels at 99,846 texel
positions and masks, including clamp-to-edge coordinates. The largest
double-precision error was below 5 × 10⁻¹⁶. A WebGPU check ran the pinned
nine-tap and paired four-tap shaders against the same HDR, depth, bloom,
AO and uniform inputs on one frame. It read the two 1280 × 720 targets
back and found 19 of 921,600 pixels differing by one 8-bit channel level.
No pixel differed by more than one. This confirms the paired filter
in the measured frame. It does not certify other GPUs or scenes.

The combined 32-step candidate saved 4.15 ms in the output pass but
the GPU span remained above the 16.67 ms frame budget. The diagnostic
switches and the candidate stayed in the local fixture. The game
keeps the pinned renderer and fog settings.
