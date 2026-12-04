# Graphics callback and presentation cadence across displays

## Investigation

The [desktop benchmark](../USAGE-DESKTOP-BENCHMARK.md) separates page callbacks
from canvas presentation. The first run used a 59.96 Hz output and presented
about 59 FPS while the page received nearly 100 callbacks per second. This
checkpoint checked whether the same renderer can present faster on the 99.96 Hz
output, and whether walking exposes a gap between worker frame delivery and
presentation.

Both outputs remained connected. The release was Graphics 1.0.132 in Ultima
`041ccfb`, served locally to Chrome 158.0.8127.88 with XWayland, AMD RDNA-2
WebGPU enabled explicitly, a 1280 × 720 viewport and DPR 1. The Standard scene,
clock and warm-up were fixed. Window origins were near (60, 70) and (2000, 70).
The default Chrome configuration returned no WebGPU adapter on either X11 or
Wayland on this station.

## Changes

The walking diagnostic held **W** during the steady sample, verified the
character displacement and correlated Chromium worker animation trace events
from the same thread as the canvas dispatcher. Normal walking samples moved
about 23.5 world units. The instrumentation did not change game code.

## Validation and delivery

| Output | Scene | Page callbacks/s | Worker animation events/s | Canvas presentations/s | Presentation interval p95 |
| --- | --- | ---: | ---: | ---: | ---: |
| 59.96 Hz | Stationary, 3 accepted | 97.69–99.54 | — | 58.92–59.69 | 19.91–21.65 ms |
| 99.96 Hz | Stationary, 2 accepted | 100.00 | — | 98.15–99.69 | 10.40–13.51 ms |
| 59.96 Hz | Walking, 2 accepted | 97.54–99.38 | 95.23–96.46 | 58.61–58.92 | 21.74–23.87 ms |
| 99.96 Hz | Walking, 4 accepted | 94.77–100.00 | 93.08–98.46 | 68.77–95.69 | 12.11–27.45 ms |

The high-refresh output can present close to 100 FPS with the stationary scene;
walking performance on that output varied even with similar worker cadence.
The slower accepted walking session dispatched 593 canvas frames in 6.5s but
presented only 447. Another high-refresh stationary sample had 12 dispatches
in 6.5s and did not identify the canvas surface unambiguously. One walking
attempt on each output also failed its controls, due to insufficient movement
on HDMI and window movement on DP. Keep those failures visible when comparing
results. Display mode alone does not explain the low samples.

A diagnostic retest confirmed a different failure mode with the window at
(2000, 69). For 6.5s the page received 1.08 callbacks/s, the worker trace
showed 1.85 animation events/s, and the canvas presented 0.92 frames/s. The
character advanced 1.48 world units. Two further trials in the same browser
reported 94.31 and 95.07 presented FPS while walking. The extreme slowdown
was visible in both callback clocks before presentation, while the 68.77 FPS
run retained a high worker cadence. These observations justify tracing
browser scheduler state and GPU/render service time separately.
