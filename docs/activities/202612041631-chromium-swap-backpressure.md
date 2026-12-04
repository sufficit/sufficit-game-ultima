# Chromium swap backpressure during low-cadence startup

## Investigation

The [display cadence checkpoint](../activities/202612041547-graphics-display-cadence.md)
found an intermittent startup below 2 FPS. These captures used the same local
Ultima release `041ccfb`, Graphics 1.0.132, Chrome 158, AMD WebGPU and XWayland.
The viewport was 1280 × 720 at DPR 1, the scene was stationary, and the window
stayed at (2000, 69) on the 99.96 Hz output during the initial samples.

## Changes

The diagnostic collected Chromium renderer scheduler, compositor and GPU trace
categories, and recorded page focus, visibility and window position. It matched
compositor swap sends and acknowledgements by their display trace ID. A separate
probe compared waiting, DOM `window.focus()`, and browser-level tab activation
through Playwright/CDP.

## Validation and delivery

| Capture phase | Page callbacks/s | Viz timer events/s | Display feedback events/s | Swap send to ACK p50 / p95 |
| --- | ---: | ---: | ---: | ---: |
| Slow startup | 1.11 | 2.22 | 1.11 | 1000.77 / 1000.83 ms |
| Normal startup | 100.00 | 100.00 | 99.63 | 9.75 / 10.31 ms |
| After tab activation in the slow run | 98.12 | 98.43 | 60.31 | 18.33 / 22.59 ms |

Viz kept reporting a 10.004 ms nominal interval. In the slow capture, the
output reported one pending swap at its limit. The next burst began immediately
after the previous swap acknowledgement. Draw-to-send p95 stayed below
0.4 ms in the slow and normal captures. This localizes the stall to swap
completion or feedback in this browser configuration. The captures do not
resolve the implementation below the browser's acknowledgement boundary.
`Display::FrameDisplayed` is a compositor feedback event, not a measurement
of panel scanout.

Three subsequent slow starts stayed at 0.94–1.56 page callbacks/s after waiting
or DOM focus. Browser-level tab activation restored 68.75, 100.00 and 97.81
callbacks/s without moving the window. The page reported itself visible and
focused throughout. The intervention establishes a recovery within this
setup, while the traced recovery also shows that callback and presentation
rates can recover to different levels.

The trace is consistent with [Chromium's display scheduler](https://chromium.googlesource.com/chromium/src/%2B/0620c921150c73ea4e1f37124ad08f4b5d319101/components/viz/service/display/display_scheduler.cc):
reaching the outstanding-swap limit marks the GPU path busy for scheduling
purposes, and the acknowledgement clears it. That scheduling flag describes
the swap queue state. It does not independently measure shader execution time.

As a one-flag comparison, adding `--disable-vulkan-surface` preserved the
AMD RDNA-2 hardware WebGPU adapter. It kept callbacks at about 60 Hz in five
additional starts with the same window position. This is a local benchmark
control for the unstable XWayland setup. The hardware WebGPU test with stock
browser settings still requires another setup.
The full desktop benchmark with that flag confirmed 60.00 canvas
presentations/s in each of three runs, with p95 intervals of 17.44–17.58 ms.
This configuration provides a repeatable 60 Hz comparison on the current
station. Keep the surface setting fixed during comparisons and use a separate
high-refresh run when evaluating the 90 FPS target.
