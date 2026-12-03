# Garden draw interval budget

## Investigation

Measure the 52.8 kg contact replay on the same physical GPU and resolution with normal browser pacing. The target is p95 at or below 16.67 ms across the main and worker paths with contact diagnostics enabled and disabled. Preserve the scene's detail. The preferred budget is 11.11 ms on a suitable display.

1. Complete — measure active mesh selection, scene callbacks and draw dispatch across the four conditions.
2. Complete — reduce terrain allocation and interop, compare the geometry byte for byte, and verify contact and resource picking eligibility in the rendered garden.
3. Complete — verify sustained pacing across the four replay conditions.

Baseline: twelve successful runs. Outer scene callbacks and active mesh evaluation exceeded draw dispatch in the garden. Candidate: cache static grass transforms and identical camera visibility calculations. Compare against the same camera path in both browser modes.

## Changes

The second candidate writes lawn attributes and indices directly into the WebAssembly output buffer, reuses the last chunk's tunnel lookup, and builds tile samples and geometry in one C# call. CPU allocation for a 256-strip fixture dropped from 97,112 to 47,752 bytes. SHA-256 matched the original buffers at 0, 1, 256 and 22,000 strips, including wide indices. RulesSmoke also exercises tunnel replacement within the same chunk. The packed grass replay has reached the preferred budget in individual worker runs. Main-thread runs have exceeded the minimum budget. Validate the final combined path using the same Chromium configuration and an AOT Release.

The first visibility-cache experiment did not demonstrate a frame-time improvement in the paired capture. The final candidate uses the original culling and world transform behavior. Render materials, density and streaming order are identical. The combined C# geometry call is checked against the original two-step path for all three procedural tiers and the authored lawn after replay.

## Validation and delivery

### Reproduction

Use a physical GPU and display above 60 Hz with normal refresh synchronization. Run the normal release catalog and terrain build, publish the Blazor site with `-p:UltimaAot=true`, and pass its wwwroot to `scripts/test-contact-pivot.sh`. Set `ULTIMA_PIVOT_SCENARIO=contact-pivot-timing`, `ULTIMA_HEADED=1`, and select the hardware driver for Chromium. Set `ULTIMA_VERIFY_GRASS=1` for builds with the single-call path. Set `ULTIMA_STAGE_TIMING=0` to measure cadence without wrapping the Babylon stages or issuing GPU queries. Use `ULTIMA_GPU_TIMING=0` to check the impact of the GPU timer on submission pacing. Report the selected adapter, actual buffer size, idle browser cadence and all runs per mode.

The draw-candidate filter skips invisible, collectible grass proxies while retaining the original scene and picking list. A regression test covers source ordering, visibility transitions and shrinking candidate lists. Stage timings split the grass, canopy, water and path callbacks from the remaining scene notifications. The rendering manager measures CPU draw dispatch including material binding; GPU timers measure elapsed WebGL work separately.

The local AOT control with GPU timer queries disabled completed all twelve replays with geometry parity enabled. Three runs met 16.67 ms, with draw interval p95 spanning 10.1–23.2 ms. Each mode drew all 130 replay frames per trial.

On the 1120 × 780 viewport (RADV Raphael, Wayland, AOT), the timer-enabled run completed all 12 replays and collected 1,560 GPU samples. Median per-run p95 was 5.85 ms for the CPU callback and 4.16 ms for WebGL GPU work. Draw interval p95 was 17.9–21.6 ms. Browser animation-frame timestamp intervals tracked the draw intervals even in trials with under 6 ms of CPU work. The blank-page median was about 10 ms and the same page often ran at 16.7 ms after the game stopped submitting draws. Two active displays ran at 59.96 and 99.96 Hz. These measurements cover submission and browser scheduling; they do not establish physical presentation latency.

Next action: reproduce on a physical session with one fixed high-refresh output, matching render sizes and recording compositor feedback alongside the full paired replay. The sustained pacing checkpoint remains open.

The published reference artifact for f940a66, served over loopback with its HTML base set to the local root, also missed 16.67 ms in all twelve timer-enabled replays (p95 16.8–22.2 ms). The experiment establishes lower C# allocation and byte-identical geometry. It does not establish an end-to-end FPS gain.

A separate native Wayland control with Chromium's default WebGL driver (radeonsi) sustained 98–100 FPS across the left, centred and right contact checks. The compositor trace reported 1,261 scheduler events at 10.001 ms and 39 at 16.666 ms during that capture. These shorter interaction checks are distinct from the three paired timing trials per mode.

With the Chromium stage hooks and GPU queries both disabled, the native Wayland matrix reached 16.67 ms in three of twelve trials, all on the worker. In a slower timing capture Chromium reported 967 scheduler events at 16.666 ms and 876 at 10.001 ms. Across whole captures, the renderer's swap-end-to-presentation p95 was 15.55 ms in the fast control and 29.17 ms in the slower run. This includes compositor queuing after WebGL submission and is a latency metric, distinct from time between draws. The two captures include startup and do not isolate a single cause.

For multi-display X11 replays, set `ULTIMA_REPLAY_WINDOW_X` to an X coordinate on the target output. The harness checks the actual window position and retains the same emulated viewport. Idle calibration reports null after a timeout so a suspended diagnostic animation cannot hang a completed replay.

During checkpoint 3, the X11 window was placed on the 100 Hz output and its position checked. Four worker trials received animation ticks roughly once per second at p95. In one of those trials the worker CPU callback p95 was 6.8 ms. Follow up within this checkpoint by validating a worker-only clock fallback against delayed and normal native ticks before delivery. Keep the native path for responsive workers.

The worker clock recovery passed the delayed-native check. Babylon normally requests native worker animation frames. When a callback stalls for at least 150 ms, the bridge races a real animation frame from the owning window. One window request is outstanding at a time. A native probe every three seconds can restore the original clock. Babylon cancels the pending callback when the game is hidden. Both sources use timestamps relative to the worker's time origin.

With native worker ticks deliberately delayed to one second and the owner window running normally, the release garden drew all 390 frames in the left, centred and right contact replays. Averages were 57.7, 59.0 and 58.4 FPS. Their p95 intervals were 16.9, 17.5 and 19.4 ms. Unit tests cover responsive native ticks, delayed timers, races, cancellation, timestamp conversion and coalesced owner requests. If the browser slows both clocks, this fallback cannot deliver a faster display tick.

Set `ULTIMA_OWNER_TIMING=1` to sample the page's own requestAnimationFrame during the replay, independently of the worker. On the X11 primary-screen run, all six worker trials drew all 130 frames, with the page visible throughout and focused at the end. Game averages were 58.0–63.2 FPS. Window p95 was 20.1–24.3 ms and worker draw p95 was 20.8–24.4 ms, within 0.7 ms of the window in each trial. None met the sustained 60 FPS threshold. In a separate two-trial capture on this desktop, intervals still reached roughly one second with recovery enabled; idle calibration was interrupted by a navigation before the matrix completed. The optional calibration now records an unavailable measurement in that case. Keep the normal-display result separate from the injected one-second-worker test. Changing the shared workstation's active display layout to isolate the remaining pacing limit requires the operator's agreement.

A local AOT replay with the table-edge stance, Sufficit.Graphics 1.0.98, native Wayland and RADV used a 952 × 663 drawing buffer inside the 1120 × 780 viewport. All twelve trials submitted all 130 frames. With contact diagnostics alternately enabled and disabled, the worker met 16.67 ms in six of six trials (p95 10.1–13.3 ms). The main thread met it in four of six (p95 10.1–21.9 ms). Four trials in each mode met the preferred 11.11 ms. The two slower main trials also had slow owner-window ticks. These figures cover the existing desktop configuration and predate the renderer package update to 1.0.123. Checkpoint 3 stays open.

### Fixed-resolution replay after workspace cleanup

The same local AOT artifact was replayed with dense grass at 952 × 663 on RADV. Each cell below gives the number of trials meeting the 16.67 ms draw-interval p95 out of three, followed by the observed p95 range. GPU queries were disabled in both new matrices. Each trial submitted all 130 frames and the grass geometry parity check passed.

| CPU stage timers | Main, indicators on | Main, off | Worker, on | Worker, off |
| --- | --- | --- | --- | --- |
| Off | 2/3 (10.1–19.8 ms) | 3/3 (10.1–15.2 ms) | 2/3 (10.1–18.2 ms) | 2/3 (10.1–18.1 ms) |
| On | 1/3 (10.1–21.3 ms) | 2/3 (10.1–21.1 ms) | 1/3 (10.1–37.6 ms) | 1/3 (10.1–42.4 ms) |

With the stage timers enabled, per-trial CPU p95 ranged from 1.3–2.3 ms for mesh evaluation, 0.1–0.1 ms for the remaining scene callbacks and 0.8–1.4 ms for draw dispatch. Owner-window tick p95 ranged from 10.1–39.9 ms. The matrices ran sequentially on the shared desktop, so their difference cannot be attributed to timer overhead alone.

Checkpoint 3 remains open. Compare browser presentation timing and CPU profiles from a fast and a slow worker trial on the current release before changing visual quality.

### Presentation and CPU profiles for the published garden

The owner-timing replay now emits User Timing marks named
`garden-pivot/{mode}/{trial}/{overlay|plain}/{begin|end}` around the push,
hold and reverse sequence. The markers delimit the interaction in Chromium's
`blink.user_timing` trace, including the short gaps between input segments.
For a CPU and compositor capture include `viz,cc,devtools.timeline,disabled-by-default-v8.cpu_profiler`.
Compare successive `Display::FrameDisplayed` timestamps within the marks;
this is compositor feedback, distinct from both JavaScript draw starts and a
physical measurement at the panel.

The [published AOT artifact for 577747d](https://github.com/sufficit/sufficit-game-ultima/actions/runs/47009296034)
was served locally after verifying its archive digest. Only the HTML base and
stored Standard dense preset were set for loopback. All twelve traced trials
submitted all 130 draws at 952 × 663 and passed grass geometry parity. On the
worker, trial 2 with the overlay had a 10.9 ms draw p95 and a 10.0 ms
presentation interval p95; all 139 display scheduler ticks requested 10.001 ms.
Worker trial 1 without the overlay had 22.2 ms draw and 23.2 ms presentation
p95; all 175 ticks requested 16.666 ms. In worker trial 3 without the overlay,
the scheduler requested 10.001 ms throughout, while draw, presentation and CPU
p95 reached 29.3, 20.0 and 21.5 ms respectively. Both browser pacing and
game-thread stalls warrant investigation. Babylon active mesh selection was
the most frequently sampled JavaScript function in the six worker interactions.

A loopback experiment rejected out-of-view flowers, ferns and mushrooms before
Babylon evaluated individual instances. On the final pose of every trial it
excluded 213 of 300 candidates; none of those passed Babylon's own frustum
test. Both comparison matrices kept stage timers on and GPU queries off, drew
all 130 frames, and checked the same geometry and contact invariants.

| Mode | Baseline → experiment, median of selection p95 | Baseline → experiment, median of draw p95 | Trials meeting 16.67 ms |
| --- | --- | --- | --- |
| Main | 1.85 → 1.80 ms | 17.70 → 17.80 ms | 1/6 → 0/6 |
| Worker | 1.85 → 1.45 ms | 13.45 → 13.40 ms | 3/6 → 3/6 |

The selection experiment stayed outside the shipped renderer. The matrices
ran sequentially on the shared desktop and the final-pose check covers only
one camera path. Next, profile the CPU-heavy worker frames individually to
separate actual execution from scheduling gaps in the elapsed callback. Use
the marked frame windows and report the display scheduler interval alongside
each result. Checkpoint 3 remains open.

Within these same markers, Chromium reported both elapsed duration and thread
CPU duration for dedicated-worker `FireAnimationFrame` events. In trial 2
with the overlay (134 callbacks), their p95 values were 7.22 and 6.21 ms.
In trial 3 without it (137 callbacks), they were 21.57 and 8.39 ms. Computing
elapsed minus CPU **per callback** before taking p95 gave 1.44 and 14.34 ms,
respectively. Thus much of the slow callback tail elapsed while the thread
was off CPU. This does not distinguish preemption from blocking on a resource.
The next capture should distinguish runnable delay from WebGL synchronization
in those frames before changing mesh quality.

A follow-up local WebGL2 worker capture used the RADV adapter with a
784 × 546 render buffer, three paired trials, and the release engine without
AOT. We matched Chromium callback timestamps and thread IDs to Linux
/proc thread schedstat and wchan samples taken approximately every 2 ms.
Of 806 callbacks in the six marked interactions, 11 exceeded 16.67 ms.
Run-queue wait advanced by at most 0.06 ms across the samples bracketing
each of those callbacks. Five callbacks took 79–96 ms and spent essentially
that whole interval on CPU. One 36.47 ms callback spent 6.41 ms off CPU
and had two futex wait samples. These samples cannot identify the lock owner.
The overlay and plain draw p95 values were 21.9/10.1, 10.1/10.2 and
10.1/10.1 ms by pair. The earlier off-CPU tail did not recur consistently.
Checkpoint 3 remains open. Capture CPU stacks during the long callbacks in
an isolated AOT run and compare the same interaction with the overlay on and off.

The lateral-grip release (92a5726) caches nearby surface triangles for each
palm during a sidestep and reuses the bend angles when solving the brace.
The local AOT matrix on the RADV integrated adapter checked rendered grass
geometry, all 130 submissions, both browser paths and both overlay settings.
With Standard automatic resolution and timing wrappers disabled, all twelve
draw interval p95 values met 16.67 ms, and ten met 11.11 ms. Main ranged from
10.1 to 14.6 ms and worker from 10.1 to 11.5 ms. Eleven trials rendered at
952 × 663 throughout. One worker trial also used 784 × 546.

Set `ULTIMA_PIVOT_NATIVE_SIZE=1` to repeat the same replay with the entire
1120 × 780 viewport at native resolution. It checks the size at every draw.
In twelve instrumented native trials, median per-trial p95 for mesh evaluation,
scene callbacks excluding nested stages, grass and draw dispatch were
2.00/0.10/1.20/1.35 ms on main and 2.10/0.10/1.05/1.40 ms on worker.
Draw interval p95 ranged from 17.3 to 21.2 ms on main and 20.4 to 23.7 ms
on worker. These are CPU stage measurements with GPU timer queries disabled.

With the stage wrappers also disabled at native resolution, 1 of twelve trials met 16.67 ms. Main ranged from 10.1 to 18.0 ms and worker from 20.0 to 21.5 ms. All frames were submitted. Checkpoint 3 stays open. Compare GPU query results at fixed resolution with the page animation cadence to isolate the cost of the larger drawing buffer.

The GPU-timed AOT baseline from before the menu restyle collected 1,560
WebGL timer samples at fixed 1120 × 780. Across the six worker runs, GPU
p95 was 5.1–9.1 ms and draw interval p95 was 20.5–24.5 ms.
Every worker run submitted all 130 frames. Some UI checks and builds ran on the
same workstation during this capture. Treat the ranges as diagnostic only.
Next compare display presentation and window animation cadence at this same
native size in isolation. Checkpoint 3 remains open.

### Native resolution and presentation on a mixed-refresh desktop

The replay now measures the interval between starts of `scene.render()` on submitted frames.
`callbackStartP95Ms` retains the earlier frame-loop metric. The owner sampler also reports
callback arrival delay relative to its animation timestamp. All timing distributions omit
the polling gaps between the push, hold and reverse segments.

An X11 control placed the test window at screen X = 2049 on the 99.96 Hz output and used
the earlier AOT artifact. On all twelve runs the window clock's p95 was 16.7–16.8 ms and
the callback-start p95 on drawn frames was 17.3–17.5 ms. Window placement alone did not
establish a 100 Hz callback cadence.

The Wayland comparison used a fresh AOT build from 5311716, RADV, a fixed 1120 × 780
buffer, the Standard garden and Babylon stage timers. Each entry below is the draw interval
p95 in ms for one of three trials. Grass parity, grip and collision assertions passed.

| Mode | Overlays on | Overlays off |
| --- | --- | --- |
| Main | 10.4, 18.0, 21.6 | 17.1, 10.3, 17.0 |
| Worker | 20.3, 26.6, 35.1 | 20.2, 10.2, 43.1 |

All 1,560 frames were submitted. The worker's third plain run had exclusively 10.001 ms
display scheduler intervals inside the replay markers, yet owner animation and compositor
presentation intervals both reached 40.0 ms at p95. The worker's complete CPU callback
p95 was 5.4 ms. This trace measures browser presentation feedback on the shared desktop.
It does not identify the cause of the missed display opportunities.

Two separate loopback experiments used the same artifact and replay. Fusing tile
visibility and wind updates removed a traversal and temporary arrays, but the median
grass-stage p95 remained 1.10 ms on main and 1.05 ms on worker. One main trial ran at
roughly one callback per second while the page reported visible and focused. Keep it in
the results. It had insufficient presentation events to calculate a presentation p95.

Requesting an opaque WebGL drawing buffer instead gave six worker trials at 10.2 ms
and six compositor presentation p95 values of 10.0 ms. The display scheduler requested
10.001 ms for every tick. Restoring the original alpha channel in fresh windows gave one
passing worker run out of six. To test whether the alpha channel caused this difference,
we alternated both contexts in one window, reversing their order in the second pair.
All twelve worker runs reached 10.1–10.2 ms and all twelve presentation p95 values
were 10.0 ms. This comparison provides no reason to change the shipped WebGL context.

Set `ULTIMA_PIVOT_SAME_WINDOW=1` for a timing control that reloads the game and stages the
same log in one browser tab. The default timing run opens a fresh browser context per
trial. The same-window control shares browser storage and caches across trials. Verify
the display clock inside each interaction using the Chromium trace; a desktop-wide
refresh-rate setting or a blank-page measurement cannot establish the in-game cadence.

With the original renderer and the same-window control, main passed all six trials
(draw p95 10.1–10.2 ms, compositor p95 10.0 ms). The worker passed the first trial
with 134 consecutive 10.001 ms scheduler intervals. In the remaining five worker trials
every scheduler interval was 16.666 ms; draw p95 was 16.8–19.6 ms. Even a reused tab
can change cadence across reloads. All twelve trials submitted all 130 frames.

A final same-window control used the two updated browser scripts from 6b71d48, the
original WebGL alpha channel and the same native AOT garden. With stage wrappers, GPU
queries, owner sampling and Chromium tracing disabled, the six main p95 values were
17.6, 17.3, 17.3, 17.2, 17.3 and 17.3 ms. Worker values were 19.6, 19.2, 19.1, 19.3,
19.7 and 19.3 ms. Both modes submitted every frame. Neither loopback renderer change
was retained. The following control tests the same replay using a separate
virtual display clock without changing the workstation's display layout.

### Isolated 100 Hz virtual output

The same local AOT artifact, with the original alpha channel and the updated
browser scripts from 6b71d48, ran on RADV at native 1120 × 780. Both runs reused
one tab per mode, kept Babylon CPU stage timers enabled, and omitted GPU timer
queries. There were three trials per mode and overlay setting, with 130
submissions and zero skipped draws in every trial.

| Virtual display | Main, on | Main, off | Worker, on | Worker, off |
| --- | --- | --- | --- | --- |
| Gamescope/Xwayland | 17.3 | 17.3–17.5 | 17.2–17.4 | 17.4–17.5 |
| Mutter/Wayland | 10.2 | 10.2 | 10.2–10.3 | 10.2 |

Values are ranges of per-trial p95 draw intervals in ms. XRandR reported
99.80 Hz inside Gamescope, while the Chromium owner callback p95 was
16.7–16.8 ms during the replay. The direct Gamescope Wayland attempt lost the
Chromium target before collecting a replay. The isolated Mutter virtual
monitor delivered a 10.1 ms owner callback p95 in all twelve runs. On Mutter,
mesh evaluation p95 was 1.1–1.8 ms, remaining callbacks 0.1 ms, and draw
dispatch 0.8–1.1 ms. Both budgets passed throughout the Mutter matrix.

To repeat the control, start a separate D-Bus session and isolated GNOME Shell
with `--headless --wayland --no-x11 --wayland-display=ultima-replay-100
--virtual-monitor=1120x780@100`. Point Chromium to that Wayland socket with
`WAYLAND_DISPLAY` and `--ozone-platform=wayland`, then run the timing replay
at native size. The physical 59.96 and 99.96 Hz outputs remained active
throughout the experiment.

The virtual output isolates the refresh cadence announced by the compositor
while the workstation's physical display arrangement remains in use.

On a fresh AOT build of 8b8bed1, Chromium's display scheduler requested
10.000 ms for every traced tick in the twelve replay windows on the same
Mutter virtual output. The game submitted all 1,560 frames and the native
dimensions, lawn geometry parity, turn and collision checks passed. The
Babylon stage timers and GPU queries were off. Chromium tracing recorded
presentation feedback.

| Mode | Overlay | Draw interval p95 (ms) | Presentation feedback interval p95 (ms) |
| --- | --- | --- | --- |
| Main | On | 18.7, 18.9, 15.8 | 16.61, 22.25, 14.44 |
| Main | Off | 13.0, 14.4, 17.0 | 12.66, 13.36, 17.93 |
| Worker | On | 25.0, 28.6, 39.7 | 27.73, 41.85, 48.82 |
| Worker | Off | 22.8, 51.7, 25.2 | 24.07, 51.01, 28.48 |

The compositor trace includes the small gaps between input segments.
Game draw statistics use intra-segment intervals. Other Chromium benchmarks
and builds ran concurrently. Linux CPU pressure (some, 10-second average)
sampled during the replays was 52–68%. Treat this as a capture under load.
A stable requested refresh cadence was insufficient in this environment.
The capture does not isolate tracing overhead, concurrent work and game
cost differences from the preceding artifact.

A repeat of that build and traced setup began after the CPU pressure average
fell below 5%. The sampled average varied from 0.03% to 16.95% during the
matrix. Eleven of twelve trials met 16.67 ms for both game draw and Chromium
presentation feedback. The first main trial with the overlay recorded
17.6 ms for draws and 18.3 ms for presentation feedback. The rest ranged
from 10.2 to 14.8 ms for draws and 10.05 to 14.32 ms for presentation
feedback. The worker met both measures in all six trials.

A control on that same build, with Chromium tracing also off, drew every
frame in twelve further trials. Eleven met 16.67 ms and ten met 11.11 ms.
Draw p95 ranged from 10.1 to 10.4 ms in ten trials. The second main trial
with the overlay reached 20.7 ms for both draw and owner intervals, and
the third reached 12.6 ms for draws. CPU pressure samples during the
matrix ranged from 0.04% to 9.95%. The tail can recur with tracing off.
This comparison cannot quantify the independent cost of tracing because
CPU pressure varied across the sequential captures.

The earlier pacing variation recurred on the isolated output with a
fixed requested refresh rate.

### Matching Babylon submission to thread CPU time

On the same 8b8bed1 AOT artifact, the main-thread replay placed a User
Timing mark immediately before and after each Babylon scene render.
Subtracting the timestamps and thread timestamps of matching marks gives
elapsed submission time and CPU time for the same browser thread. The
difference includes time spent off CPU, such as scheduling or blocking.
The six runs matched all 780 submissions to trace pairs.

With indicators on, draw-interval p95 was 10.3–10.6 ms, submission CPU
p95 was 4.25–5.80 ms and per-frame off-CPU p95 was 0.01–0.11 ms. With
indicators off, the corresponding ranges were 10.3–12.1 ms, 4.27–6.73 ms
and 0.01–0.64 ms. The three submissions longer than 10 ms came from one
run with indicators off. They took 10.31–13.24 ms elapsed, including
3.55–5.25 ms off CPU. The previous 20.7 ms draw-interval p95 did not
recur. These observations identify the waiting portion of the captured
submissions and leave scheduling versus synchronization unresolved.

### Acceptance on the current Release AOT build

On 2026-12-03 the Release AOT client and terrain worker were built from
ba84a05 and served over loopback. Chromium used WebGL2 through ANGLE Vulkan
on the Ryzen integrated RADV adapter and an isolated 100 Hz Mutter
Wayland output. The 1120 × 780 native buffer, same-window control, scene
assets and dense lawn were retained. Browser tracing, Babylon stage
wrappers and GPU timer queries were disabled during acceptance.
The browser and game used normal frame scheduling without an FPS cap.
Ten-second host CPU pressure samples during the benchmark ranged from
0.00% to 1.68%.

| Execution | Contact indicators | Draw interval p95 by trial (ms) |
| --- | --- | --- |
| Main | On | 10.3, 10.2, 10.2 |
| Main | Off | 10.2, 10.2, 10.2 |
| Worker | On | 10.2, 10.2, 10.3 |
| Worker | Off | 10.2, 10.2, 10.7 |

Each trial submitted 130 draws with zero skips. All twelve met the
16.67 ms target and the preferred 11.11 ms target. Across all trials,
mean submission cadence ranged from 99.9 to 101.2 FPS.
The browser checks passed for the sampled grass vertices and indices
at all three procedural tiers and the authored lawn, collectible grass
candidate filtering, contact and turn direction, reverse movement,
restored collision and browser errors. With indicators on, the palm
residual check passed.

Acceptance measures intervals between scene draw starts during gameplay
segments. Earlier traced runs measured compositor feedback separately and
showed larger delays under concurrent host load. The physical 59.96 Hz
and 99.96 Hz outputs remained active throughout acceptance. The table
describes the isolated 100 Hz replay on the reference GPU.
