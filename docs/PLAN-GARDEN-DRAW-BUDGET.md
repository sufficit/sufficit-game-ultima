# Garden draw interval budget

Measure the 52.8 kg contact replay on the same physical GPU and resolution with normal browser pacing. The target is p95 at or below 16.67 ms across the main and worker paths with contact diagnostics enabled and disabled. Preserve the scene's detail. The preferred budget is 11.11 ms on a suitable display.

1. Complete — measure active mesh selection, scene callbacks and draw dispatch across the four conditions.
2. Complete — reduce terrain allocation and interop, compare the geometry byte for byte, and verify contact and resource picking eligibility in the rendered garden.
3. In progress — repeat the paired runs, verify sustained pacing, and record delivery.

Baseline: twelve successful runs. Outer scene callbacks and active mesh evaluation exceeded draw dispatch in the garden. Candidate: cache static grass transforms and identical camera visibility calculations. Compare against the same camera path in both browser modes.

The second candidate writes lawn attributes and indices directly into the WebAssembly output buffer, reuses the last chunk's tunnel lookup, and builds tile samples and geometry in one C# call. CPU allocation for a 256-strip fixture dropped from 97,112 to 47,752 bytes. SHA-256 matched the original buffers at 0, 1, 256 and 22,000 strips, including wide indices. RulesSmoke also exercises tunnel replacement within the same chunk. The packed grass replay has reached the preferred budget in individual worker runs. Main-thread runs have exceeded the minimum budget. Validate the final combined path using the same Chromium configuration and an AOT Release.

The first visibility-cache experiment did not demonstrate a frame-time improvement in the paired capture. The final candidate uses the original culling and world transform behavior. Render materials, density and streaming order are identical. The combined C# geometry call is checked against the original two-step path for all three procedural tiers and the authored lawn after replay.

## Reproduction

Use a physical GPU and display above 60 Hz with normal refresh synchronization. Run the normal release catalog and terrain build, publish the Blazor site with `-p:UltimaAot=true`, and pass its wwwroot to `scripts/test-contact-pivot.sh`. Set `ULTIMA_PIVOT_SCENARIO=contact-pivot-timing`, `ULTIMA_HEADED=1`, and select the hardware driver for Chromium. Set `ULTIMA_VERIFY_GRASS=1` for builds with the single-call path. Use `ULTIMA_GPU_TIMING=0` to check the impact of the GPU timer on submission pacing. Report the selected adapter, actual buffer size, idle browser cadence and all runs per mode.

The draw-candidate filter skips invisible, collectible grass proxies while retaining the original scene and picking list. A regression test covers source ordering, visibility transitions and shrinking candidate lists. Stage timings split the grass, canopy, water and path callbacks from the remaining scene notifications. The rendering manager measures CPU draw dispatch including material binding; GPU timers measure elapsed WebGL work separately.

The local AOT control with GPU timer queries disabled completed all twelve replays with geometry parity enabled. Three runs met 16.67 ms, with draw interval p95 spanning 10.1–23.2 ms. Each mode drew all 130 replay frames per trial.

On the 1120 × 780 viewport (RADV Raphael, Wayland, AOT), the timer-enabled run completed all 12 replays and collected 1,560 GPU samples. Median per-run p95 was 5.85 ms for the CPU callback and 4.16 ms for WebGL GPU work. Draw interval p95 was 17.9–21.6 ms. Browser animation-frame timestamp intervals tracked the draw intervals even in trials with under 6 ms of CPU work. The blank-page median was about 10 ms and the same page often ran at 16.7 ms after the game stopped submitting draws. Two active displays ran at 59.96 and 99.96 Hz. These measurements cover submission and browser scheduling; they do not establish physical presentation latency.

Next action: compare compositor presentation feedback against browser deadlines on the same replay. Keep the 16.67 ms acceptance threshold unchanged.
