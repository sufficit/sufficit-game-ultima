# Grass model quality

## Investigation

Close grass used two similarly shaped blades per tuft. A fixed camera in the
garden showed gaps and little variation in the silhouette.

## Changes

- Generate original seeded ribbon geometry with varied lengths, spread, taper,
  curved tips and green to dry tones. The full tuft uses five rooted blades,
  while the economy tuft uses three. Every tile still uses a single draw.
- Increase the near sampling density at every setting. Preserve the existing
  one-triangle distant clump and transition bands.
- Tie grass ambient fill to daylight. Keep wind driven by the interpolated local
  vector and retain wetness shading.
- Store geometry in bounded typed arrays. A maximum-density tile has at most
  14,400 vertices and uses 16-bit indices. The asset is procedural and introduces
  no third-party model or texture.

## Validation and delivery

- Terrain WASM, Release publish, 383 C# checks and 34 JavaScript tests passed.
- Compared local WebGL screenshots from the same close-up camera. The tested
  near tile at normal density increased from 560 to 1,920 leaves. Its distant
  counterpart remained at 185 triangles.
- Three local 1280×800 WebGL2 worker samples recorded median trial GPU p95
  of 5.81 → 6.90 ms. This is GPU elapsed time on the test host.
- Verified the live full and economy geometry and weather response in WebGL,
  including worker mode. Confirmed live shader readiness and wetness inputs in WebGPU.
- Verified code commit `33ae6b6` live. [Pages run](https://github.com/sufficit/sufficit-game-ultima/actions/runs/46446667660).
