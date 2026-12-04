# Headed Chromium trace for fog frame pacing

## Investigation

The [headless replay](202612040453-fog-sustained-pacing.md)
measured 55.67 submissions/s on the four-tap candidate and a 16.53 ms
GPU span p95. Its counters could not identify which canvas frames
reached the display compositor. This experiment follows that path
in a visible browser window.

## Changes

The local Release AOT worker uses Graphics 1.0.123 and the staged
four-tap shader from the prior experiment. Compare it with the pinned
shader in Chromium 158 on AMD RDNA 2, at 1280 × 720 Standard detail and
a fixed world instant of 2026-11-30 12:00 UTC. The input alternates
camera turns and the runner verifies focus, visibility, hardware
WebGPU and actual motion. The main matrix uses Chromium's X11
backend under the host Wayland session.

The worker adds trace marks at callback entry, packet generation
and WebGPU submission. The analysis locates the canvas frame sink
by matching the worker's dispatches to Viz receive events, preserving
64-bit trace IDs as text. It joins the received surface ID to the Viz
aggregation's display ID and requires matching `DrawAndSwap` completion
and `Display::FrameDisplayed` timestamps. It counts the first
confirmation for each new game canvas frame and excludes already
counted canvas images retained in later composites. It trims 200 ms
from each end to avoid incomplete joins.

Chromium's [frame pipeline](https://chromium.googlesource.com/chromium/src.git/+/main/docs/life_of_a_frame.md)
describes the presentation stages. The [display trace implementation](https://chromium.googlesource.com/chromium/src/+/HEAD/components/viz/service/display/display.cc)
uses presentation feedback for these markers. They are browser
feedback rather than an external measurement of the panel.

## Validation and delivery

The X11 matrix interleaves three traced runs per shader and three
untraced candidate controls. A native Wayland control adds one
original and two candidate traces. Each cell reports the median of
the run statistics, except the pooled receive and presentation counts.
The replay lasted about eight seconds per window. The native browser
and X11 browser ran under the same host Wayland session with more
than one monitor refresh rate.

| Browser and shader | WebGPU submissions/s | New canvas images confirmed/s | Interval p95 between confirmations | Timed GPU pass span p95 |
| --- | ---: | ---: | ---: | ---: |
| X11, pinned | 28.39 | 14.98 | 85.29 ms | 34.60 ms |
| X11, candidate | 55.71 | 29.87 | 39.40 ms | 16.54 ms |
| Wayland, pinned | 28.55 | 16.54 | 110.02 ms | 34.10 ms |
| Wayland, candidate | 54.80 | 31.26 | 50.01 ms | 16.41 ms |

X11 received all 1,317 candidate canvas frames associated with
worker submits in the trimmed windows. Viz aggregation included
695, and those 695 obtained presentation feedback. Wayland received
770 candidate frames and included and confirmed 441. Canvas images
missing from this aggregation path account for the dominant loss.

On X11, the candidate's p95 was 1.71 ms from packet start to WebGPU
submission and 0.14 ms from canvas dispatch to Viz receipt. For the
presented frames, the corresponding p95s from receipt to aggregation
and from aggregation to display feedback were 35.60 ms and 39.56 ms.
The end-to-end p95 from WebGPU submission was 71.37 ms. The stage
percentiles need not add up. The trace recorded repeated
[swap throttling](https://chromium.googlesource.com/chromium/src/+/3b1fde9febfcc601ee133d1d590345dfa6ca0ee8/components/viz/service/display/display_scheduler.cc)
with the pending-swap limit reached. This locates the stall after the
worker handoff and does not identify which downstream layer caused it.

The X11 candidate sent 55.64 submissions/s as captured by the
in-app series with tracing, and 56.68 with tracing disabled. The
submission p95s were 35.80 ms and 35.10 ms. The untraced control
measures submission cadence only. Presentation remains measured
through trace feedback.

### In-flight WebGPU limit

The staged worker then limits its uncompleted WebGPU submissions to
one or two. On each submit it tracks completion through the queue
fence. On a later animation callback it skips frame encoding while
the limit is occupied, keeping the existing accumulated simulation
time. This limit is independent of Viz's own pending swap limit.
The shader and render size are the same as in the unlimited candidate.

Two short X11 windows per limit yielded the following results. Rates
and percentiles are medians of the two windows. Confirmation counts
pool their trimmed windows.

| In-flight limit | Submissions/s | New canvas images confirmed/s | Confirmed / received | Confirmation interval p95 |
| --- | ---: | ---: | ---: | ---: |
| One | 41.89 | 41.95 | 598 / 598 | 30.41 ms |
| Two | 52.33 | 51.63 | 736 / 746 | 25.91 ms |

The two-submission limit reduced the p95 from WebGPU submit to
presentation feedback from 71.37 ms in the main candidate runs to
31.20 ms in the shorter controls. The one-submission limit removed
the observed loss at aggregation in its two windows, with a lower
presentation rate. The better result at two gives evidence that
unbounded GPU work was contributing to the queueing behavior in
this experiment. It does not establish the platform behavior under
other loads.

Two native Wayland windows with the two-submission limit confirmed
53.18 and 55.74 new canvas images per second. Of 795 canvas images
received, 771 were aggregated and confirmed. The p95 confirmation
intervals differed between the windows, at 40.01 and 20.11 ms.
The improvement in throughput therefore coexisted with variable
presentation cadence.

Keep the two-submission limit as a staged candidate. These windows
do not demonstrate sustained 60 FPS or stability under other workloads
and graphics backends. No renderer implementation, deployment setting
or default changed.
