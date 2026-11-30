# Model preview: full catalog and part inspection

## Investigation

The `/graphics/` preview was the first application of the Sufficit Graphics
WebGPU renderer, but it showed three hand-picked assets and offered only orbit
and zoom. The library has since gained picking, live scene edits, GPU resource
release and KTX2 textures, and Ultima pinned version 1.0.43.

Highlighting one part needs a material that can be edited alone: several parts
of a model can share a material. The library had no way to copy one, so
`Material.Clone()` was added there first (Sufficit Graphics `125229d`,
package 1.0.52).

Every packaged asset loads in the library: the catalog has nine models, most
with one mesh split into two parts by material (trunk and leaves, for example),
and the flowers with seven.

## Changes

- The preview lists every asset of the game catalog in catalog order, with
  player-facing names and the catalog id as fallback.
  [Preview page](../../src/Pages/GraphicsPreview.razor)
- A card shows the model's parts, triangles, materials and textures, and the
  adapter that draws it.
- A click on the WebGPU path identifies the part under the pointer, with its
  material and distance to the camera, and highlights only that part with an
  emissive copy of its material. A click on empty space or a new model clears
  the selection. Picking runs in C# against the Sufficit Graphics scene; the
  WebGL fallback keeps orbit and zoom.
  [Inspection](../../src/Pages/GraphicsPreview.Inspection.cs)
- `Sufficit.Graphics.Formats.Gltf` and `Sufficit.Graphics.WebGpu` move from
  1.0.43 to 1.0.52.
- New browser scenario `model-preview` in
  [WorldCollisionE2E](../../tests/WorldCollisionE2E/ModelPreview.cs): all
  catalog models offered, adapter reported, a click at the centre identifies a
  part, a model change replaces the facts and clears the selection, and no page
  or console errors.

## Validation and delivery

- Release publish with the assets built by `scripts/build-assets.sh`,
  RulesSmoke and the JavaScript suite passed locally.
- `model-preview` passed on the maintainer's desktop GPU (AMD, WebGPU
  adapter `amd rdna-2`): 9 models, the click identified `Pine_4 (material
  Leaves_Pine)` at 15.84 m, the mushroom replaced the facts (2 parts, 138
  triangles, 2 materials) and cleared the selection, with no errors. A
  screenshot showed only the pine's leaves highlighted, the trunk unchanged.
- Another work stream changed the same page meanwhile (light-direction
  indicator, wind, water and rain); both are kept: the details card and picking
  work with them, and the facts describe the asset before the preview adds its
  water surface. The scenario passed again on the merged tree.
- [GitHub Pages](https://github.com/sufficit/sufficit-game-ultima/actions/runs/46328166777)
  served build `0c8d343548cb5090913c8795d5a2c02c07ae7be2`, which contains
  `88dbbac`. `model-preview` passed against the production site with the same
  results.
- In headless Chrome, `--use-vulkan=native` makes page screenshots of the
  WebGPU canvas black on this desktop as well, while the scene renders. The
  scenario reads page state, so it is not affected.
