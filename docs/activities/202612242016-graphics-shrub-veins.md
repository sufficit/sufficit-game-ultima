# Shrub leaf veins in the Graphics scene

The default renderer now shows the leaf veins that only the Babylon.js shader plugin (`game-shrub-material.js`) drew.

- The veins are multiplied once into the shrub's color atlas (`assets/foliage/bilberry-veins.webp`, 12 KB) by
  `scripts/bake-shrub-veins.cjs`, so no frame computes them. Mipmaps fade them with distance.
- `GraphicsGameScene.Shrubs.cs` checks the file's hash and swaps the texture when the model loads, for scattered, bent
  and placed shrubs. If the download fails, the shrub keeps its original texture.
- Cutout alpha is identical at full size; opaque coverage differs by at most 0.01 down to 32 x 32.
- The atlas is uploaded uncompressed, about 1.4 MB with mipmaps, instead of block compressed.

The shade fill of the same plugin is a constant light of 0.14 times the shrub's own atlas, the value the Babylon.js
PBR shrub used (`game-canopy.js`). It adds one texture sample per shrub pixel and stays on at night. It is an
approximation of the plugin's minimum brightness, which the library's materials cannot express. The dust's daylight tint
is left out on purpose, because this scene already lights the puffs.

Validation: pending. The GitHub workflow compiles it and runs the checks; the look on a real GPU has not been seen.
