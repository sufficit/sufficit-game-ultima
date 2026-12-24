# The Sufficit.Graphics scene draws within the Standard pixel budget

## Context

The Babylon.js scene's Standard profile caps the rendered area at 1280 × 720 device
pixels and lowers it further under sustained frame pressure (`WorldFluidityBudget`).
The Sufficit.Graphics scene had no such rule: its automatic resolution was the native
device pixel ratio of the whole view. On the reference integrated GPU (AMD RDNA 2) it
held 56 FPS at 1280 × 720 and 28 FPS at the native resolution, with the output pass
alone at 25–30 ms ([parity record](../docs/activities/202612040310-graphics-renderer-parity.md)).
Since [the default renderer switched](default-renderer-graphics.md), every visit pays
that cost. On 2026-12-21 the maintainer reported that the game is still very slow.

## Decision

1. With the resolution set to automatic, the scene draws at the native device pixel
   ratio while the view fits the Standard pixel budget (1280 × 720 device pixels), and
   at a lower ratio above it, keeping the view's aspect ratio. The rule lives in the
   engine (`WorldSceneResolution.Ratio`) and serves the worker and both pages.
2. A manual resolution stays a share of the native ratio on every screen, as before.
3. Since 2026-12-23 the renderer library's dynamic resolution is also on for desktop GPUs:
   when frames stay above the target, the scene and its canvas shrink in steps down to half
   per axis, and grow back when frames get fast. The maintainer reported a near-zero frame
   rate with the static budget already published. See the
   [activity record](../docs/activities/202612231445-graphics-fluidity.md).
   Since 2026-12-24 the target is 16.7 ms (60 fps) in steps of 0.0625, with the library's
   `HoldRefresh` rule ([record](../docs/activities/202612240328-hold-60-fps.md)). Earlier targets
   were 33.3 ms and 25 ms ([record](../docs/activities/202612232250-dynamic-resolution-target.md)).

## Consequences

- A 1920 × 1080 view at device pixel ratio 1 draws at 1280 × 720 and the browser scales
  it up, as with the Babylon.js scene. Views inside the budget are unchanged.
- Input, picking and labels stay in CSS pixels.
- A player who prefers sharpness over frame rate can choose a fixed percentage in the
  Graphics panel.
- The standalone `/graphics-game` page is unchanged: it starts the scene with a scale of
  1, so it keeps the native ratio. The budget applies to the game page and to the
  environment page, which both start at the automatic resolution.
- The Babylon.js scene is not affected.
