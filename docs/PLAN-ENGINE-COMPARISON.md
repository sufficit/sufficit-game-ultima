# Comparison with other engines

Status 2026-12-25: protocol proposed, nothing measured. Until the table at the
end has results, no document may claim that this engine is faster than another.

## Engines

| Engine | Why | Version |
|---|---|---|
| Sufficit.Graphics | The renderer under this engine | The package the game pins |
| three.js, `WebGPURenderer` | JavaScript reference on the same browser API | Pin at the first run |
| Babylon.js, `WebGPUEngine` | JavaScript reference and the game's previous renderer | Pin at the first run |

Unity, Evergine and KNI are C# engines with a web target and belong in a second
round: each needs its own toolchain. A result against the two JavaScript engines
says nothing about them.

## Scene

The viewer's forest (`ForestDemo` in sufficit-graphics) with 2,000 trees and no
wind: 4,000 nodes over two meshes and two materials.

- Export node transforms, vertices and indices from C# once and load that file in
  every engine. The positions come from a seeded .NET `Random`, which JavaScript
  does not reproduce.
- Same camera path, field of view, near and far planes, and one directional light.
- Same canvas size in physical pixels, with dynamic resolution off.
- Same MSAA sample count. Shadows, fog, bloom and ambient occlusion off.
- Two variants: one node per tree part, and each engine's own instancing. Report
  both, because the first favours whoever batches automatically.

Compare screenshots before timing. A missing object or light voids the run.

## Measurement

1. Same computer, browser version, window and power plan. Record all of them.
2. Seven seconds of warm-up, then 600 frames.
3. Report p50 and p95 frame interval, CPU time per frame and GPU time per frame.
   At a capped refresh rate the intervals tie at the refresh period, so CPU and
   GPU time decide the comparison.
4. Five runs per engine in alternating order, each in a fresh page. Report the
   median and the spread; a difference inside the spread is a tie.
5. Software rendering only checks that the pages work. It gives no result.

## Results

| Engine | Variant | Hardware | p95 interval | CPU | GPU |
|---|---|---|---|---|---|
| All | Both | GTX 1050 Ti | Not measured | Not measured | Not measured |

## Checkpoints

1. Pending. Export the scene and write the three pages.
2. Pending. Check the images against each other.
3. Pending. Measure on the owner's GTX 1050 Ti and fill in the table.
4. Pending. Repeat with a C# engine that has a web target.
