# Coily groom comparison in Sufficit.Graphics

## Investigation

The auburn office fixture showed a strongly divided, symmetric silhouette.
The previous algorithm placed coil clumps on a regular angular grid. This
comparison holds avatar, tint, diameter, coverage samples, camera settings
and office lighting constant so that the shape is the difference under test.

## Changes

- Shape the close coily groom from 22 region-specific guides with longer,
  overlapping crown locks and shorter temple and nape locks. Blend the
  neighbouring axes and vary coil radius and phase inside each lock. The
  100,000 individual shafts still attach to the verified scalp triangles.
- Use the same diameter, oil, dryness, flex and weather inputs as before.
  The regular guide path still renders the straight, wavy and curly profiles.
- Reviewed an editable Blender 4.5 LTS guide scene against the bind scalp
  extracted from the verified Innerscene asset. The Blender scene contains
  the guide curves, not the full game groom.

## Validation and delivery

- Compared Release AOT Chromium captures of the same synthetic avatar from
  the front and at an oblique angle. The new silhouette overlaps the old
  centre part and tapers toward the sides. Fine edge speckle remains.
- The Graphics office scenario passed for both builds, including all four
  patterns and live tint changes. The candidate also passed the roofless
  weather scenario. RulesSmoke, all 44 JavaScript tests and Release
  publication builds passed.
- In the instrumented comparison at 1280 × 800 on AMD RDNA 2, both coily
  captures were within 67–69 GPU ms. These short samples are indicative, and
  the dense close-up still exceeds the frame budget on this adapter.
- The Ultima main branch delivers the update through GitHub Pages.
