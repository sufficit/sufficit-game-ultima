# Frame timing during heavy log contact

## Investigation

The contact replay had previously timed the movement call and the interval between draws. Its last movement sample ended the phase before the draw was recorded, and the first draw interval could include time waiting for the test driver. The revised capture measures intervals only between draws in the same input phase.

## Changes

Run the paired profile on a published wwwroot using the existing release test runner:

```bash
ULTIMA_PIVOT_SCENARIO=contact-pivot-timing \
ULTIMA_CHROMIUM_ARGS='--enable-features=Vulkan --use-vulkan=native --use-angle=vulkan --disable-vulkan-surface --ignore-gpu-blocklist' \
bash scripts/test-contact-pivot.sh /path/to/publish/wwwroot
```

These Chromium flags select the physical GPU on the tested Linux system. The script defaults to SwiftShader otherwise. Each isolated page loads the garden and the player skin, stages the right end of the same 52.8 kg log at the obstacle, warms up for two seconds, pushes for 75 simulation steps, holds for 15 and reverses for 40. The C# driver alternates the overlay order between pairs. It runs three pairs on the main thread and three in the worker. The original mirrored and centred collision tests remain the default scenario.

The test instruments the browser render loop in memory. Simulation measures entry through the player movement call (including input and collider synchronization). Preparation covers the following pose, camera, character, contact and scene updates up to draw scheduling. Submission measures wall time inside Babylon's scene.render(), including its callbacks. CPU denotes elapsed render callback time through the final tick. GPU elapsed queries cover scene.render() on WebGL2, excluding invalidated queries and reporting null when unsupported. CPU and GPU work can overlap. Per-stage p95 values cannot be added. Skips count simulation callbacks where the game did not draw. Draw intervals measure scheduling, not physical presentation.

## Validation and delivery

Local Release, Chrome 158 headless with normal frame pacing, WebGL2 on AMD Radeon integrated graphics (RADV Raphael/Mendocino), viewport 1120 × 780. All comparisons use fresh browser contexts and the same default graphics settings.

Median of the three run-level p95s in milliseconds, with median average FPS and the range of run-level draw p95s.

| Mode | Overlay | Movement | Simulation | Preparation | Submission | CPU callback | GPU | Draw interval (range) | Avg FPS |
|---|---|---:|---:|---:|---:|---:|---:|---:|---:|
| main | off | 0.60 | 0.60 | 1.80 | 5.60 | 8.30 | 3.59 | 16.80 (16.80–16.80) | 60.0 |
| main | on | 0.80 | 0.80 | 2.60 | 6.50 | 9.00 | 3.67 | 21.20 (17.40–22.70) | 60.0 |
| worker | off | 0.50 | 0.50 | 2.20 | 6.50 | 9.00 | 3.56 | 16.90 (16.80–26.90) | 59.5 |
| worker | on | 0.50 | 0.50 | 2.20 | 6.50 | 8.40 | 3.58 | 16.80 (16.80–16.80) | 59.5 |

Across all runs: 1560 callbacks, 0 skipped draws, 1560 GPU samples. Actual render sizes: 784x546. Runs within the 60 / 90 FPS p95 budgets: 0 / 0 out of 12.

Babylon submission was the longest measured CPU stage in every group. The physical GPU used about 3.6 ms at this resolution. The overlay increased median submission and preparation time on the main thread. The worker results varied between runs and did not show a consistent overlay penalty. Scheduling close to 60 Hz dominated the median draw interval. These headless callback timings do not establish display latency or sustained 90 Hz performance. To investigate spikes, trace Babylon's active-mesh evaluation, render callbacks and draw submission alongside browser scheduling under normal display synchronization on the target device.

The Release publish, RulesSmoke, 36 Node tests, the 12 timed replays and the six mirrored/centred contact regressions passed locally. Measurements cover this short garden interaction. A long camera traversal, rain, and physical display presentation require separate measurements.
