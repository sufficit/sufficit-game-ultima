# Inactive material texture reads

## Investigation

The [opaque pass profile](202612041241-opaque-pass-profile.md)
identified the baked terrain material as the largest removable
group in the Standard garden. The scene shader reads the main
material maps before checking which ones the material uses.

## Changes

Use the same staged Release AOT Ultima build with Graphics 1.0.123
and retain the four-step fog prototype in every case. Change only
the main draw pass in the local fixture. Compare these candidates:

- Uniform flags guard each optional core map read. Use neutral
  values for inactive reads and keep the tangent-frame UV and
  derivative calculations.
- The same conditions use pipeline constants for the material's
  five core map flags, so unneeded read paths can be removed when
  the pipeline is compiled.
- Restrict pipeline specialization to the baked terrain palette.
  Its material supplies base color and uses factors for the other
  inputs. Other draws use the original pipeline.

Layered terrain reads keep their existing dependencies. The
emissive lookup retains the original terrain-normal condition.
The Ultima test garden uses baked terrain, so this experiment
does not establish layered terrain parity.

## Validation and delivery

The fixed-camera experiment uses headless Chromium on AMD RDNA 2
at Standard 1280 × 720, with time fixed at 2026-11-30 12:00 UTC.
Each table entry is the median of three interleaved run
percentiles. GPU span covers the first through last timed passes,
separate from the CPU and compositor.

The sampled fixed-camera packet contains 449 draws. Of these,
43 had none of the five core maps, 405 had only base color and
one had base color and a normal map. Other texture slots and
terrain layer flags do not participate in this count.

| Variant | Opaque p50 / p95 | GPU span p95 | Pipeline changes | Additional fixture pipelines |
| --- | ---: | ---: | ---: | ---: |
| Original shader | 4.51 / 4.61 ms | 16.71 ms | 43 | 0 |
| Uniform map flags | 4.37 / 4.48 ms | 16.43 ms | 43 | 5 |
| Pipeline constants per map combination | 3.61 / 3.71 ms | 15.73 ms | 46 | 6 |
| Baked terrain palette only | 3.85 / 3.93 ms | 15.92 ms | 45 | 1 |

The general specialization saves 0.91 ms in the opaque p95 and
0.98 ms in total GPU p95. The palette-only variant saves 0.79 ms
in total GPU p95. The extra pipeline count measures the local
fixture, which keeps the original pipeline cache and adds the
test variants. A production implementation can encode the map
bits in the existing material pipeline key.

Each image check draws the reference and candidate from the same
packet and shadow maps, compares every pixel in linear HDR and
compares the depth attachments before the output pass. The fixture
covers five stationary and seven moving frames per variant and
weather combination.

| Candidate | Weather | Paired frames | Pixels with any color or depth difference |
| --- | --- | ---: | ---: |
| Uniform map flags | Clear | 12 | 0 |
| Pipeline constants per map combination | Clear | 12 | 0 |
| Pipeline constants per map combination | Heavy rain | 12 | 0 |
| Baked terrain palette only | Clear | 12 | 0 |
| Baked terrain palette only | Heavy rain | 12 | 0 |

The headed walk uses native Wayland with ANGLE reporting OpenGL
ES 3.2 and the explicit Vulkan/WebGPU flags from the
[sustained queue comparison](202612041208-fog-play-queue.md).
Two approximately 19-second replays per variant cover
45.36–45.83 m and keep the submission queue unbounded.
The compositor trace counts new canvas frames with presentation
feedback. Rates are medians of the per-run measurements.

| Walking variant | GPU span p95 | Submitted FPS | Presented FPS by run | Median presented FPS | Presentation interval p95 | Lowest 5 s FPS |
| --- | ---: | ---: | --- | ---: | ---: | ---: |
| Original shader | 16.89 ms | 51.66 | 38.82 / 40.59 | 39.71 | 46.76 ms | 32.0 |
| Pipeline constants per map combination | 16.06 ms | 55.24 | 54.41 / 50.32 | 52.36 | 28.34 ms | 48.2 |

The shader specialization improved both timed GPU span and confirmed
presentations in the measured route. The performance sample is one
adapter, two runs per variant and explicit WebGPU launch flags.
Neither variant maintained 60 presented FPS. Default hardware
WebGPU validation remains open in the parent plan.

A synthetic glTF fixture from the game's model workshop adds
materials with metallic/roughness, normal, occlusion and emissive
maps in isolation and a material with all five core maps. The
placement bounds and all five map combinations were present in
the compared packets. All 12 additional paired frames matched
exactly in HDR color and depth.

Keep the material specialization as the integration candidate.
Production work can use Sufficit.Graphics' shared material feature
bits, preserve the existing pipeline readiness path, and validate
the layered terrain sample and material edits in the browser and
native executors. This experiment changes no runtime package.
Validation includes 12 fixed-camera timing runs, four headed
traces, 72 paired frames and 44 passing JavaScript tests.
