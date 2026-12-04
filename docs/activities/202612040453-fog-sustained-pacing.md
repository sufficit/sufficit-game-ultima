# Sustained frame pacing with four-tap fog shadows

## Investigation

The [thin shadow follow-up](202612040445-fog-thin-shadow-validation.md)
measured a 16.51 ms GPU p95 with the four-tap candidate during a
short moving-camera run. This experiment compares longer replay
windows and measures the submission cadence alongside browser
animation callbacks. It uses the pinned original and the staged
candidate as separate renderer configurations.

## Changes

A local probe timestamps each successful WebGPU submission, using
the worker's monotonic clock. It sends batches of 24 observations
and uses the time origin to align them with page animation-frame
timestamps. The timed variant records GPU pass durations into the
same batches. The untimed variants leave GPU query and readback
disabled. The primary matrix omits per-frame diagnostic callbacks.

The replay uses headless Chromium on AMD RDNA 2, the same staged
Release AOT worker and pinned Graphics version, Standard detail at
1280 × 720 and the daylight world instant 2026-11-30 12:00 UTC.
The camera alternates left and right during the record window, and
the runner verifies a horizontal turn. The page stays visible
throughout each measurement. No renderer source changes enter
the game.

## Validation and delivery

Submission intervals measure work sent to WebGPU, and page callbacks
measure the browser's animation cadence. They do not count frames
actually shown by the compositor. GPU span measures the interval
between the first and last timed passes and leaves CPU work out.

The matrix interleaves three 17.5-second windows per configuration.
FPS and interval percentiles are medians of the three window
statistics. The percentage above 25 ms pools the three windows.

| Configuration | Submissions/s | Submission p95 / p99 | Intervals above 25 ms | Page callback p95 | GPU span p95 |
| --- | ---: | ---: | ---: | ---: | ---: |
| Pinned original, query off | 28.19 | 101.30 / 121.40 ms | 34.65% | 100.00 ms | — |
| Four-tap candidate, query off | 55.67 | 35.60 / 48.40 ms | 13.37% | 33.30 ms | — |
| Four-tap candidate, query on | 55.78 | 35.10 / 49.90 ms | 15.30% | 33.30 ms | 16.53 ms |

Turning timestamp queries and readback off did not restore a stable
60 Hz submission cadence. In the untimed candidate, 167 of 398 long
submission intervals overlapped a long page interval by more than
8 ms. A long interval here means over 25 ms. Another 267 long
submission intervals were followed immediately by a submission less
than 8 ms later. The timings show both browser callback stalls and
bursts of worker submissions. The overlap does not establish a
cause on its own.

An earlier short pilot was excluded after its camera check sampled
settled endpoints where alternating turns canceled. The matrix
checks the angle while a direction is still held.

### Callback and canvas controls

Two shorter windows used the same candidate and recorded the worker
callback timestamps, the beginning and end of packet generation, and
the queue submission. Two other windows used an offscreen texture
of the same size and format. The offscreen control still acquires
the canvas texture, but the final pass does not draw into it. GPU
query readback was off in all four windows.

| Destination | Submissions/s by window | Submission p95 by window | Worker callback p95 by window | Callback timestamp to packet start p95 |
| --- | ---: | ---: | ---: | ---: |
| Canvas | 56.33, 56.73 | 33.20, 32.80 ms | 33.20, 16.80 ms | 12.70, 12.30 ms |
| Offscreen | 55.66, 56.29 | 34.60, 33.80 ms | 33.30, 33.20 ms | 12.80, 12.50 ms |

Packet generation p95 was 1.0–1.3 ms and encoding through submission
p95 was 0.6–0.9 ms in these windows. Removing the write to the
canvas target did not improve the measured cadence. The data shows
late worker callbacks and a gap before packet generation. These
probes cannot identify whether browser scheduling, GPU backpressure
or another process caused that gap, and they do not measure physical
display presentation.

The candidate improves throughput over the pinned build but did not
sustain the 60 FPS target. Keep it in the staged fixture. A headed
trace can correlate worker callbacks, GPU work and compositor
presentation before further shader changes.
