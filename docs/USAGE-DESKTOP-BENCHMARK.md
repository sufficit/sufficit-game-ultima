# Desktop presentation benchmark

Measure the stationary Standard scene in the Graphics worker and at a fixed
in-game time, with live simulation and multiplayer disabled. Use a published
release with a `build.json` containing its revision and keep both builds on the
same host and network path when comparing them.

Run on a real desktop with hardware WebGPU. On Linux/X11 (or XWayland), pick a
monitor, record its active refresh rate, and place the entire browser window
inside it. Keep the monitor, Chrome version, GPU driver, browser flags and
window position fixed throughout the comparison. Keep the window visible and
focused. Native Wayland can restrict programmatic window positioning. The
benchmark checks the reported window position before accepting the trial.
The following command uses an example AMD/Vulkan setup:

```bash
export ULTIMA_CHROMIUM=/usr/bin/google-chrome
export ULTIMA_HEADED=1
export ULTIMA_BENCH_DISPLAY='DP-1 59.96 Hz'
export ULTIMA_BENCH_ORIGIN=60,70
export ULTIMA_CHROMIUM_ARGS='--ozone-platform=x11 --enable-unsafe-webgpu --enable-features=Vulkan --use-vulkan=native --ignore-gpu-blocklist'
dotnet run --project tests/WorldCollisionE2E -c Release -- desktop-benchmark
```

The default site is GitHub Pages. Set `ULTIMA_SITE` to another release URL
ending in `/` to compare builds. Run the releases in alternating invocations
on the same desktop. The report starts with the build and environment metadata
followed by three JSON samples. Each trial opens a fresh browser context with
HTTP cache and service workers disabled. Operating-system and GPU-driver
caches may persist between trials.

- **Startup** covers navigation to the Graphics ready marker. It records
  browser-observed startup time, the time to the scene's ready signal, and the
  callback and presentation series in that interval. Zero presented frames
  during startup is a valid result when Chrome confirms presentation during
  the subsequent steady window.
- **Steady** follows seven seconds of warm-up and samples for 6.5 seconds.
  Both series report the event count, measured duration, rate in hertz and p95 interval
  in milliseconds. `presentation.firstMs` measures time from the phase start
  to the first confirmed canvas presentation.

The presentation series correlates Chromium's offscreen canvas surface with
compositor display feedback. The tool rejects ambiguous surface matches or
missing presentation evidence. It counts distinct display timestamps for the
canvas, while callbacks count page `requestAnimationFrame` events. Presentation
feedback measures the browser/compositor path. Physical display scanout is
outside the measurement. The benchmark is intended for controlled comparisons
on the same desktop; the software-rendered release checks in CI test behavior.

Protocol reference: [Chrome DevTools Protocol Tracing](https://chromedevtools.github.io/devtools-protocol/tot/Tracing/).

## XWayland swap stalls

On the measured AMD/XWayland setup, adding `--disable-vulkan-surface` to
`ULTIMA_CHROMIUM_ARGS` preserved hardware WebGPU and stabilized the 60 Hz
comparison. Keep this flag consistent between the builds being compared.
Use a separate configuration for high-refresh measurements. The workaround
changes which browser surface path is exercised.
