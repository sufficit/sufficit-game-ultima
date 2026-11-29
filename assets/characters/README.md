# Reference humanoid

| File | Purpose |
| --- | --- |
| [humanoid-reference.blend](humanoid-reference.blend) | Editable Blender 4.5 LTS master with a skinned mesh and named armature. |
| [humanoid-reference.glb](humanoid-reference.glb) | Neutral glTF 2.0 reference for the future player skin binding. |
| [build_reference.py](build_reference.py) | Procedural authoring and deformation checks for this reference. |

This original Ultima reference uses the [repository MIT license](../../LICENSE).
It has four flat-color materials and no textures. The mesh forms one connected surface across the shoulders, pelvis and crotch.
Sleeves share a border with the torso and blend chest and shoulder weights. The wrists drive placeholder hands, while the
finger bones are present for later weighting. The reference has no gameplay
collider or animation clips. See the
[implementation plan](../../docs/PLAN-HUMANOID-SKINNED-RIG.md) for integration.

## Rest transforms

The 1.75 m reference shares the playable default arm pivot ratio of 0.80518
with the C# model. The sleeve opening follows separate measurements from
the sole to the acromion (1.435 m) and axilla (1.324 m).
[Shoulder reference study](../../docs/activities/202611270952-humanoid-shoulder-references.md)

Bone heads follow the [neutral pose contract](../../docs/USAGE-ANIMACOES.md#humanoid-bind-pose-contract)
and stable C# joint IDs. The implicit actor root becomes a bone at the origin.
During authoring, Ultima coordinates `(x, y, z)` become Blender
`(x, -z, y)`. The GLB export converts back to Y-up, so its bind pivots
match the C# coordinates in metres.

A bone tail points toward its first child with a distinct head when available.
Leaf bones and coincident pivots use a short positive Blender Z tail where
needed. A tail defines Blender's local orientation. Retargeting must use the
exported rest rotations and the skin's inverse bind matrices instead of
treating the bone axes as identity.

## Rebuild and validate

From the repository root, use .NET 10 and Blender 4.5 LTS. To rebuild the
procedural reference, run the following commands. Artistic edits to the
master can also be exported from Blender with skinning enabled and animation
export disabled.

```bash
dotnet build tools/Ultima.RigExport -c Release
dotnet run --project tools/Ultima.RigExport -c Release --no-build > /tmp/ultima-anatomy.json
blender --background --python assets/characters/build_reference.py -- \
  /tmp/ultima-anatomy.json assets/characters/humanoid-reference
```

The checked export uses Blender 4.5.3 LTS. It contains 74 bones, one skin,
and four material primitives. The Blender source mesh has 679 vertices.
The build checks closed mesh edges, normalized weights, and independent
shoulder, hip, knee and ankle deformation. The production Babylon.js version imported
the GLB in Chromium and verified its skin, exact hierarchy, joint pivots
within 0.05 mm, and deformation at both shoulders, the hip, knee and ankle. The Khronos glTF
validator reported zero errors and warnings.

## Innerscene local player

The local player uses the Innerscene skin by default. Select `?avatar=procedural`
to exercise the previous renderer, or `?render=main&gpu=0` for WebGL on the main
thread. Remote peers, NPCs and contact shapes use the procedural avatar.
It inherits the profile's height through uniform scale. Its proportions and
bind pose come from the source model.

The shirt, trousers and boots are independent skinned layers. The complete
opaque body remains underneath. The fitted shirt uses the full-resolution
Innerscene surface. An offline cut forms the collar, sleeves and hem. It
interpolates the source joint weights at the cut, welds UV seams, and
simplifies the connected garment in Blender. A small clearance follows
the body's shape with additional room around the waistband. The trousers
and boots use connected cross-sections with the same rig. Airflow moves the shirt hem
and trouser cuffs, and a second morph compresses the back of the fabric
against the floor. The UUID selects garment colors and an optional scarf.

[Innerscene's Human Base Mesh](https://www.innerscene.com/tools/library/3d-parts/human-base-mesh-with-editable-53-bone-rig-8e7c8ab1)
is a CC0 derivative of the MakeHuman/MPFB anatomical base. The source file
`human-base-rigged.glb` has SHA-256
`f3cd655e44af0a79786b1b4349c4acf1ae342fe6bd0d5fc714e68470dea1b429`.
The preview reduces the 107,024-triangle body to 18,000 triangles and adds
5,260 garment triangles while retaining the 53-bone skeleton. The shirt has
2,700 triangles and up to four normalized weights per vertex.

### Rebuild the fitted shirt

Use the full-resolution `human-base-rigged.glb` linked above, Blender
4.5.3 LTS, and Python 3 with NumPy. Run the commands from the repository
root. Set `source_glb` to the downloaded file.

The body and shirt use separate builds from the same source. Use the
full-resolution surface for the shirt cut, weld the cut mesh, and then
simplify it. The already decimated gameplay body has open edges that
propagate into the garment if used as the fitting surface. The authoring
script interpolates skin weights at the cuts and limits each vertex to
four normalized joint influences.

```bash
source_glb=/absolute/path/to/human-base-rigged.glb
build_dir=$(mktemp -d)
printf '%s  %s\n' \
  f3cd655e44af0a79786b1b4349c4acf1ae342fe6bd0d5fc714e68470dea1b429 \
  "$source_glb" | sha256sum --check
```

Continue after the source checksum passes.

```bash
blender --background --python-exit-code 1 --python assets/characters/build_innerscene.py -- \
  "$source_glb" "$build_dir/body.glb"
blender -t 4 --background --python-exit-code 1 --python assets/characters/fit_body_shirt.py -- \
  "$source_glb" "$build_dir/shirt.json"
python3 assets/characters/layer_garments.py "$build_dir/body.glb" "$build_dir/shirt.json" \
  "$build_dir/innerscene-preview.glb"
sha256sum "$build_dir/innerscene-preview.glb"
cmp "$build_dir/innerscene-preview.glb" assets/characters/innerscene-preview.glb
```

For an unchanged rebuild, `cmp` should pass. For an intentional fit
change, replace the checked-in GLB with the
candidate. Update the expected SHA-256 in `loadPlayerSkinPreview` in
[game-core.js](../../src/wwwroot/js/game-core.js) before building the game.

Adjust the collar, cuffs, and hem in `cut_shirt` in
[fit_body_shirt.py](fit_body_shirt.py). Coordinates are in metres in the
source A-pose. Keep the 5 mm upper-body clearance as the starting point
and tune additional ease around the waistband. The
[close-fit morphs](garment_geometry.py) limit air and floor deformation
so that the thin garment can move over the opaque body.

### Validate the fitted shirt

Build the local game with the .NET 10 SDK and `wasm-tools` workload, then
serve the published site from the final command.

```bash
bash scripts/build-models.sh
bash scripts/build-assets.sh
bash scripts/build-terrain.sh
dotnet publish src/Ultima.csproj -c Release -o "$build_dir/release"
python3 -m http.server 18568 --bind 127.0.0.1 --directory "$build_dir/release/wwwroot"
```

In another shell at the repository root, run the outfit scenario with a
Playwright Chromium installation or set `ULTIMA_CHROMIUM` to a local
Chromium executable.

```bash
export ULTIMA_SITE=http://127.0.0.1:18568/
ULTIMA_MODE=main dotnet run --project tests/WorldCollisionE2E -c Release -- outfit-posture
ULTIMA_MODE=worker dotnet run --project tests/WorldCollisionE2E -c Release -- outfit-posture
```

The [outfit scenario](../../tests/WorldCollisionE2E/PlayerOutfitPosture.cs)
checks the connected shirt, four continuous openings, opaque body,
airflow response, and posture transitions. Also compare the same avatar
from the front, side, and rear in idle, walking, and crouching. Check the
shoulder profile, cuff clearance, and rear hem over the trousers.
The [delivery record](../../docs/activities/202611290054-body-fitted-shirt.md)
documents the approved fit and its remaining rear-hem overlap.

### Try the long-sleeve outfits

On the local player's game URL, use `?outfit=long-sleeve` for the long-sleeve
shirt or `?outfit=hoodie` for the same garment with a lowered hood. The two
previews share a GLB and use the normal outfit colors. The hood rests on
the upper back and follows the chest. The hoodie excludes the scarf to
avoid overlapping pieces at the neckline.

To regenerate the preview, repeat the fitted-shirt build with
`--long-sleeve` appended to the `fit_body_shirt.py` command. Pack the result
into `innerscene-long-sleeve.glb` and update that entry's checksum in
[game-core.js](../../src/wwwroot/js/game-core.js). The
[`outfit-preview` scenario](../../tests/WorldCollisionE2E/PlayerOutfitPreview.cs)
checks both URL options and the default shirt fallback.

### Garment motion

The shirt, trousers and lowered hood move independently of the bone
poses. [PlayerOutfit](../../engine/Ultima.Terrain/PlayerOutfit.cs) integrates
fore-aft and lateral springs from movement, turning, gait and wind. The
renderer blends the [baked offsets](garment_motion.py) along the free
edges. The upper torso and hood attachment retain their original fit.
Ground contact reduces the response and uses a separate compression
shape. The hood remains down during the preview.

The authoring step adds movement targets to both character GLBs. Use
`outfit-posture` and `outfit-preview` to check airflow in the game. The
RulesSmoke suite checks movement direction, inertia and return to rest.

### GIM3D garment references

[GIM3D](https://github.com/PietroMsn/GIM3D#data) provides posed,
scan-like PLY meshes with per-vertex labels for skin and garments.
The [paper](https://diglib.eg.org/items/3af2b9a5-28f3-46ab-bfbb-27107fc8e4b9)
describes how the authors fused the source garments and body, and where
that step can create bridges around the arms. The PLY and label files
describe a posed surface. Ultima needs a separate garment in bind pose
with weights on its own rig.

Use the paper's examples to compare sleeve and chest volume visually in
similar poses. For a controlled test, author any clothing adjustments on
the Innerscene avatar, and repeat the Chromium pose checks above with
the same avatar, animation, camera, and lighting. This keeps body shape
and pose from affecting the comparison.

The [dataset terms](https://github.com/PietroMsn/GIM3D#license) restrict use
to non-commercial scientific research and identify additional third-party
terms. A sample-based segmentation trial belongs in a separate research
environment under those terms. Distribution of a GIM3D-derived game
asset would require permission covering that use.

### Player rig and motion

The render bridge carries the C# pose through the existing Babylon transform
nodes to 18 mapped joints using actor-space rotation deltas. It lowers the
arms from the imported A-pose. After the gameplay contact pass, C# solves
both leg chains against the procedural ankle positions with a rest-height
offset for the imported soles. C# damps the visual pelvis relative to the
support surface and limits its height to the available leg reach. The renderer keeps
the posed foot orientation when applying the solve. Targets outside the
available reach are clamped.

The stride phase also drives visual pelvic rotation and lateral transfer,
thoracic counterrotation, clavicle motion, elbow flexion and wrist follow-through.
These curves are tuned for the preview and fade with the gait weight.

The preview uses 1.65 m/s walking and 4.15 m/s sprinting limits. The walking
stride is slightly shorter and grows smoothly with speed. The swing foot
uses a shallower arc with a soft takeoff and landing. The two-bone solve
preserves the foot targets as the visual body settles.
