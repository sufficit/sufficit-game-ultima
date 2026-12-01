# Avatar realism: closed body, skin image and eyes

## Investigation

The player avatar had no textures: one flat skin colour, no eyes, garments with vertex tints only. Close to the
camera the skin was drawn in flat patches with dark hairlines between them.

- 4,709 of 15,001 body positions carried different normals on vertices in the same place.
- Welded by position, the 18,000-triangle body had 19,653 edges used by a single triangle: the earlier
  reduction worked on the mesh as imported, split at texture seams, and pulled the two sides of each seam apart.
- The body's texture coordinates are MakeHuman's, and its scale is MakeHuman's (1 dm = 0.1 m) with the origin
  lifted 0.846 m, so MakeHuman's CC0 skin and eye assets fit without remapping.

## Changes

- Body reduced again from the 107,024-triangle CC0 source to 32,000 triangles with the seams welded first:
  48,000 edges, every one shared by two triangles, 17,021 vertices (the old body had 21,028 for 18,000 triangles).
- MakeHuman CC0 skin image embedded at 2048 px and eyeballs with an iris image bound to the head joint.
- Tools: `avatar-body` (replace the body surface, joints matched by name), `avatar-face` (normals, skin image,
  eyes), and buffer compaction so replaced data leaves the file.
- The game tints the skin image by the player's tone relative to the image's mean colour. Appearance code moved
  from `character-skin-preview.js` to `character-appearance.js`.
- Each avatar file went from 1.6 MB to 2.0 MB.

## Validation

- Local build, main renderer: close-ups of face, bust, body, back and hand before and after; no hairlines, no
  flat patches, no skin through the garments.
- E2E `outfit-preview`, `outfit-posture`, `poses`, `skin-feet` (main) pass; the expected body size is now
  65,757 indices after the 10,081 covered triangles are hidden.
- RulesSmoke and `node --test tests/*.test.mjs` pass.

## Limitations

- No eyebrows, eyelashes or hair yet; the same pack has them and they fit by the same translation.
- One skin image for every player: tone is a tint, and there is no female or aged variant.
- Eye colour from the profile is not applied; the iris is brown.
- Garments still have no fabric texture or normal detail.
- The reduction step is done in Blender by hand, as documented; the repository accepts no Python sources.
- Not checked in the Graphics renderer.
