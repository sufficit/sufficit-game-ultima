# Dynamic resolution that reaches the canvas

## Investigation

With the [40 fps target](202612232250-dynamic-resolution-target.md) live, the player's Intel gen-9 GPU reported on
2026-12-23, view 1536x730, shadows off:

| UTC | Drawn at | Fps | GPU | Output | Opaque |
|---|---|---|---|---|---|
| 23:18 | 1.3 | 11.6 | 83.8 ms | 68.6 ms | 14.6 ms |
| 23:48 | 0.6 | 36.0 | 27.9 ms | 16.3 ms | 11.1 ms |
| 23:54 | 1.3 | 12.8 | 81.5 ms | 66.9 ms | 14.0 ms |

The output pass runs at the canvas size. The library shrank only the scene first, so that pass kept its cost, the
step brought too little gain and was undone.

## Changes

- Sufficit.Graphics packages from 1.0.132 to 1.0.137 in the engine, the page and the rules checks. Library commit
  `66d60fa` lets the dynamic reduction reach the canvas.

The lighter fog of library commit `8c91bbb` is not in this version; it comes with 1.0.139.

## Validation and delivery

The library passed its required tests. The gain on the player's GPU is still to be measured.

Delivered as commit `f0b0ef6`: branch run 51472938781 and Pages run 51475175593 completed with success, including the
browser release checks. On 2026-12-24 at 00:57 UTC the live `build.json` reported `f0b0ef6` and the integrity check of
the page (4 files) and the loader (65 files) returned VERIFIED.
