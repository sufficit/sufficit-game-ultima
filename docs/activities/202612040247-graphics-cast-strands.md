# Full-density cast hair in Sufficit.Graphics

## Investigation

The first Graphics groom rendered 4,096 static shafts over the original mesh.
The Babylon close-up reference used 100,000 rooted shafts and deformed their
exposed lengths in wind and rain. This update prioritizes that same density
and appearance before a separate performance pass.

## Changes

- Sample each root by area on the verified head mesh. Keep the initial two
  stations fixed at the scalp. Vary growth length, clump phase and shaft
  diameter (25–125 μm) around the profile's typical diameter.
- Render straight, wavy, curly and coily shafts as tapered ribbons. Oil affects
  clumping, root color and surface roughness. Dryness changes tip splay and
  highlights.
- Use a GPU skin palette for flex, phased flutter and rain drag. Longer and
  thinner shafts flex further. Wind and actor motion drive the bend. Exposed
  shafts darken, settle and dry over time. The overhead scene geometry provides
  shelter.
- Build the near groom in batches for the closest head (2.7 m enter, 3.1 m
  leave). Use only the shafts for near coverage and the authored haircut at
  distance. Keep the existing scene and diagnostics compatible.

## Validation and delivery

- Release publish of Ultima and Release AOT publish of the terrain worker
  completed. RulesSmoke and 44 JavaScript tests passed.
- The Chromium office scenario verified all four full-density profiles,
  the distance transition, wind, exposure and drying in the roofless fixture,
  shelter with the roof present, and the rejected-GLB fallback. The Babylon
  office regression also passed. Captures used the synthetic browser fixture.
- Three alternating straight-hair pairs on integrated AMD RDNA 2, at
  1280 × 800 in Chromium, gave a median of the run medians of 22.66 GPU ms
  and 42.0 FPS with authored hair, and 39.13 GPU ms and 25.2 FPS with 100,000
  strands. Draws rose from 157 to 202. The detailed view falls below the
  60 FPS target on this adapter. Dense curl modes were verified visually but
  were not timed in steady state.
- The Ultima `main` branch delivers this change through GitHub Pages.
