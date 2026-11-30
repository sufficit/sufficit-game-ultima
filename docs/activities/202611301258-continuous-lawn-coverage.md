# Continuous garden lawn coverage

## Investigation

The player's screenshot showed visible clumps and exposed, low-frequency
green ground between them. The previous terrain detail was downsampled into
a 512-pixel texture per 32 m chunk, so it lost the scale of short blades.
[ambientCG Grass 004](https://ambientcg.com/view?id=Grass004) provided a
dense lawn color map under CC0.

## Changes

- Sample one shared 512-pixel lawn texture every 1.4 m in world space. This
  keeps detail aligned between chunks and available at all viewing distances
  through texture filtering.
- Copy the existing grass-coverage alpha plane into an 8-bit mask for each
  chunk. The mask follows terrain paints, water and excavations. Keep the
  base terrain until the shared texture finishes loading.
- Match blade colors to the lawn surface. The decorative 5–10 cm strips
  retain their alpha cutouts, streaming limits, wind and wetness.

## Validation and delivery

- Release publish, RulesSmoke and 37 JavaScript tests passed.
- Matched gameplay captures showed continuous turf and the blended dirt
  path at the normal camera height and at an oblique close-up.
- Chrome WebGL2 main/worker and Chrome WebGPU main compiled and rendered
  the shared texture and chunk mask.
- In a stationary WebGL2 worker test, the previous GPU frame medians were
  5.37–5.61 ms (p95 5.74–5.84 ms). With turf they were 5.61–5.84 ms
  (p95 5.94–6.06 ms), across three 3-second samples on this machine.
- [Pages run 46455638261](https://github.com/sufficit/sufficit-game-ultima/actions/runs/46455638261)
  served commit `99b3d8d92dc4a3eeb997ea8bdbbc1c4b8cdb7fd6`.
  The published WebP hash matched. The live garden rendered the material
  in Chrome WebGL2 main and worker.
