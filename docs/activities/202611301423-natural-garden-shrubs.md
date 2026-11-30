# Natural garden shrubs

## Investigation

The reported garden frame showed a dark, solid berry shrub. The replacement
source was [tevy Bilberry Bush v1](https://tevy.dev/models/bilberry-bush),
with individually shaped leaves, open branching and small berries. Both
downloaded levels matched the source catalog hashes and are CC0.

## Changes

- Keep `scenery.bush` as the world and resource model ID and keep the
  existing scatter count and scale. The asset uses the existing soft
  vegetation behavior.
- Use the 2,834-triangle model nearby and the 88-triangle model beyond
  21 m, reduced to 13 m in Economy. The far model needs no foliage
  deformation texture or separate world instance.
- Preserve the alpha-tested foliage atlas in Standard and PBR materials.
  Give the asset a dedicated light fill for garden shade and reuse the
  local canopy wind and wetness on the detailed model. Keep its base fixed.

## Validation and delivery

- Both original asset hashes, the Release publish, RulesSmoke and 40
  JavaScript checks passed.
- Chrome WebGL2 main/worker and WebGPU main loaded 120 shrubs with the
  intended texture, cutouts, distance tier and wind shader. The browser
  probes verified fixed roots, wind data and darkening during heavy rain.
- The local close-up showed recognizable stems and individual leaf
  silhouettes after enabling alpha testing and adding the shade fill.
- The browser also rendered the distant mesh in Economy and PBR modes.
  Economy used the 13 m transition and PBR used 21 m.
- Across three 3-second stationary WebGL2 worker samples, local median GPU
  time was 5.92–6.02 ms with the new shrubs versus 5.72–5.77 ms previously.
- [Pages run 46472252911](https://github.com/sufficit/sufficit-game-ultima/actions/runs/46472252911)
  published `c98e744b3b8df80cee5c3481d7a34eab0f9c7aab`. The live build marker
  and shrub hash matched. The production WebGL2 worker verified the shrub
  textures, LOD registration, 120 instances and response to wind and rain.
