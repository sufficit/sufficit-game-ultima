# Directional surface flow

## Investigation

Grass used discrete wind vectors per tile and an oscillating multiplier whose
phase shifted when the sampled wind changed. All painted water shared one
normal-map offset advancing on the same texture axis.

## Changes

- Sample grass wind at tile corners and damp the values continuously. Interpolate
  the vector at the blade root and use it directly for horizontal bending.
- Allow the prevailing world wind to rotate through the compass.
- Calculate painted-water current from the downhill terrain gradient, with a
  dead zone for flat pools. Apply independent UV flow transforms to each brush
  while sharing normal-map storage. Recompute current after terrain edits.
- The current animates the surface within the painted area. Water volume and
  erosion remain outside this model.

## Validation and delivery

- Terrain WASM and Release web publishing passed, along with 381 C# checks and
  32 JavaScript tests.
- A local WebGL pixel test placed the same blade in west, calm and east
  conditions. Its upper silhouette moved from x≈340 to 450 to 561 pixels.
- Local and published Chromium tests exercised WebGL main and worker and
  WebGPU main. They confirmed opposite grass directions, agreement at shared
  tile corners, a stationary flat pool and opposite paint flows on mirrored slopes.
- Verified commit `0451336` live. [Pages run](https://github.com/sufficit/sufficit-game-ultima/actions/runs/46444181088).
