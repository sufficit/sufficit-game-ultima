# Garden shrub leaf textures

## Investigation

The close-up showed near-uniform green leaves. The pinned Bilberry atlas
contains several leaf color variants, a central rib and a 256 px tangent-space
normal texture. The Standard rendering path discarded that normal texture
and a constant fill dominated the atlas colors in shaded areas.

## Changes

- Keep the authored cutout atlas and retain its normal map in the detailed
  Standard shrub with a reduced strength. Support lighting from both sides
  of the thin leaf surfaces.
- Restore gamma-space input to Standard lighting when the glTF color
  texture is hardware-decoded to linear. Use the resulting atlas color as
  the shade floor so leaves, stems and berries retain separate hues.
- Add filtered veins and subtle color variation inside the eight leaf atlas
  cells on the detailed model in Standard and PBR. Lower the contribution
  as the screen footprint shrinks. The distant mesh uses the coarse atlas.

## Validation and delivery

- Release terrain and game builds, RulesSmoke and 42 Node checks passed.
- Compared the authored atlas and in-engine close-ups. Chrome verified
  the normal map and detail shader, alpha cutouts, LOD and rainfall response.
- WebGL2 worker, WebGPU main and PBR main passed on the exact rebased build.
  The worker regression verified the character still opens the branches
  and the contact pressure returns to zero.
- The full-scene local WebGL2 worker benchmark yielded medians of
  6.12–6.27 ms versus 5.96–6.07 ms on the prior local build.
- Visual comparison used WebGL2. The headless Vulkan-backed WebGPU
  screenshot/readback returned a uniform frame and the same destroyed-texture
  submit error before and after this change. WebGPU shader and material
  checks passed independently of that readback.
- [Pages run 46477684045](https://github.com/sufficit/sufficit-game-ultima/actions/runs/46477684045)
  deployed `4dd4956d25b3b1dce4e19d2f9c5fb0bef5e3bac7`. The live build marker
  and material script hash matched. The production WebGL2 worker
  verified the normal texture, vein shader, distance tier and wetness.
