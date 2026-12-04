# Office hair fidelity across renderers

## Investigation

Both renderers already supported 100,000 rooted shafts in the detailed view.
Babylon ignored the explicit hair tint when fitting a portrait, while Graphics
could replace it with the inferred tint. The strand generators also seeded from
different names. With the same auburn profile, a close-up showed darker midtones
and more pronounced subpixel speckle in Graphics.

## Changes

- Make explicit packed sRGB hair color win over portrait inference on both paths,
  including a color-only update for a cast member who is already visible.
- Seed both strand generators with the stable cast ID. Use the authored tint to
  drive the Graphics PBR pigment, with a midtone lift calibrated on the office
  fixture. Keep the original strand geometry and weather controls.
- Use four multisample coverage samples in authored Graphics cast scenes.
  The full render resolution remains tied to the device and its render scale.

## Validation and delivery

- Release publish and Release AOT worker publish completed. RulesSmoke and all
  44 JavaScript tests passed.
- The Chromium office scenario passed in both renderers, and Graphics also
  passed with the roof removed. The test applies two explicit colors over a
  synthetic portrait, waits for the full groom and checks Graphics sample count.
  Captures of the same auburn coily fixture show closer midtones, with lighter
  highlights remaining on the Babylon pass.
- On AMD RDNA 2 at 1280 × 800, the straight-hair sampling comparison measured
  about 42 GPU ms and 21 FPS with MSAA 4x. The 2x per-axis resolution trial
  used about 105 GPU ms and delivered about 12 FPS. The earlier 1x sample baseline
  ran at about 39 GPU ms and 25 FPS. The detailed groom remains below the
  60 FPS goal on this adapter.
- The Ultima main branch delivers the update through GitHub Pages.
