# Automatic performance reports

## Investigation

Tuning the Sufficit.Graphics scene depended on the player copying the `?gpuTiming=1` panel by hand. After the fog step
reduction (88cdde8) the player's Intel gen-9 measured 33.0 FPS at drawing ratio 0.7, with GPU 28.3 ms (output 16.8,
opaque 11.1, bloom 0.4), against 27.5 FPS at 0.4 and GPU 34.1 ms before. The draw counts differed (353 and 762), so the
two samples are not an exact comparison. The player asked for these figures to reach the API by themselves.

## Changes

- `js/graphics-telemetry.js` samples the scene every 5 seconds and posts a summary after 30 seconds, then once a minute:
  medians, the worst frame rate and the longest C# time. It skips hidden pages, retries after a failure with at most five
  waiting reports, and stops when the server lacks the route.
- Only published builds report. Local copies and automated browsers stay silent; `?telemetry=0` turns reporting off and
  `?telemetry=1` insists. GPU pass timing is now on for reporting pages, where the adapter supports it.
- `POST /v1/analytics/performance` stores allow-listed measurements, the build, the graphics adapter and a random session
  id that changes on every load. It stores neither the player nor the address. The address is used in memory for the rate
  limit (6 reports a minute). `GET` on the same route lists the newest reports, filtered by `build`, `session` and `limit`;
  like the other analytics routes, it is public.

## Validation and delivery

The JavaScript suite passed (55 tests), as did the `performance`, `diagnostics` and `guardian-telemetry` server scenarios.
The cost of GPU timestamp queries on the player's machine is not measured.

The server route needs its own release on Sufficit Run. Until then the game stops reporting at the first refusal.

Delivery: commit e71c21e reached main on 2026-12-23; in Pages run 51453208680 the build, the five release checks and
the packaging passed. The published site was checked at 22:38 UTC: build.json is e71c21e, the renderer is graphics, and
the 4 page files and 65 loader files match their declared hashes. No report has been received from a real player yet.
