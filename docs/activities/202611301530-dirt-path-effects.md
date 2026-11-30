# Detailed dirt path, boot tracks and dust

## Investigation

[Stony Dirt Path](https://polyhaven.com/a/stony_dirt_path) and [Gravel Ground 01](https://polyhaven.com/a/gravel_ground_01)
are CC0 scans from Poly Haven. The first has the compacted soil and embedded
pebbles suitable for the garden. The second covers most of the surface with
loose gravel. The existing terrain palette already identifies exposed dirt,
and the garden polls actual shoe poses to compress grass.

## Changes

- The 512 × 512 WebP repeats every 2.2 m in world coordinates. The soil and lawn
  share a chunk material and a two-channel coverage mask with gutters across
  chunk edges. The pebbles and leaf fragments are part of the texture.
- Contacts reuse the grass shoe sampling. Airborne shoes and grass do not leave
  dirt traces. A recyclable batch of ground-conforming boot prints fades over
  time, faster in rain.
- One particle system renders short-lived dust puffs. Particles take their
  horizontal velocity from the local east/north wind vector at the point of
  contact. Wet ground suppresses the dust. The economy renderer limits the
  garden to 48 prints and 64 dust particles in flight.

## Validation and delivery

- The weather and terrain tests include dirt coverage and water paint. RulesSmoke,
  all 43 JavaScript tests and the Release publish passed.
- Chromium passed with the WebGL worker, the main-thread WebGL renderer and
  main-thread WebGPU. Walking produced tracks and dust, moving onto the lawn
  stopped both, and heavy rain suppressed dust while retaining new prints.
- With 2.6 m/s in the HUD, the dry dust left the shoe at 1.12 m/s in the same
  direction, consistent with the ground-level drift multiplier of 0.44.
- Implementation commit `5dff4d6` is included in Pages build `6e3a755`.
  The [successful workflow](https://github.com/sufficit/sufficit-game-ultima/actions/runs/46484220146)
  superseded the earlier run. The texture served by Pages matched the
  repository file byte for byte.
- The production garden passed the Chromium worker smoke test with WebGL.
  A 1.9 m dry walk left six prints and emitted 30 particles. The final puff
  moved at 0.92 m/s with a 2.1 m/s wind in the HUD. Heavy rain yielded new
  prints and zero dust emissions.
