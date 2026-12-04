# Coily fibre look development in Sufficit.Graphics

## Investigation

The regional guides removed the strongly symmetric part but still produced
nearly uniform frizz across the crown. The base PBR material also used the
same roughness in every direction. This pass adapts the layered populations,
sparse flyaways and full-density review from
[Blender Expert Skills](https://github.com/edemaistre/blender-expert-skills/blob/2c03822b33152cebe2f8fce2dded39de4ad8265c/blender-hair/SKILL.md)
to the C# groom and the existing WebGPU material interface.

## Changes

- Use independent seeded populations for tighter coils, primary locks and
  flyaways. The primary locks share their guide's turn cadence and converge
  more strongly toward the tips. The smaller coils have a separate cadence.
  Only the flyaways receive the dryness-dependent tip displacement.
- Keep the verified root positions and 100,000 shafts. Darken the roots with
  vertex colour and provide shaft tangents for anisotropic highlights.
  Broaden the dry highlights while preserving the rain roughness response.

## Validation and delivery

- Compared the full-density front and oblique captures at 1280 × 800 on
  integrated Radeon RDNA 2. The new capture shows more defined locks and a
  less uniform outline. Subpixel grain remains on the silhouette.
- Short GPU samples in the matched fixture were 69.34 ms before and
  67.70 ms after. The measurements remain in the same performance range.
- The Graphics office scenario passed in the covered and roofless fixtures.
  Release AOT worker, Release application publish, RulesSmoke, and all
  44 JavaScript tests passed.
