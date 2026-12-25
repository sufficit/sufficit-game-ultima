# Reference humanoid

| File | Purpose |
| --- | --- |
| [humanoid-reference.blend](humanoid-reference.blend) | Editable Blender 4.5 LTS master with a skinned mesh and named armature. |
| [humanoid-reference.glb](humanoid-reference.glb) | Neutral glTF 2.0 reference for the future player skin binding. |

This original Ultima reference uses the [repository MIT license](../../LICENSE).
It has four flat-color materials and no textures. The mesh forms one connected surface across the shoulders, pelvis and crotch.
Sleeves share a border with the torso and blend chest and shoulder weights. The wrists drive placeholder hands, while the
finger bones are present for later weighting. The reference has no gameplay
collider or animation clips. See the
[rig validation record](../../docs/activities/202611291511-humanoid-rig-terrain-contact.md) for integration.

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

The checked-in Blender master is the editable source. Export its skinned
mesh as a GLB with animation export disabled. The .NET tools expose the
current anatomy contract and check triangle counts, joint names and skin weights.

```bash
dotnet run --project tools/Ultima.RigExport -c Release > /tmp/ultima-anatomy.json
dotnet run --project tools/Ultima.Tools -c Release -- inspect-rig assets/characters/humanoid-reference.glb
```

The checked export uses Blender 4.5.3 LTS. It contains 74 bones, one skin,
and four material primitives. The Blender source mesh has 679 vertices.
The original export was checked for closed mesh edges, normalized weights, and
independent shoulder, hip, knee and ankle deformation. The production Babylon.js version imported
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
The body is the 107,024-triangle source reduced to 32,000 triangles as one
closed surface, with 5,260 garment triangles and the 53-bone skeleton. The shirt has
2,700 triangles and up to four normalized weights per vertex.

### Body surface, skin and eyes

The body keeps MakeHuman's texture layout and scale, so MakeHuman's CC0 assets
fit it unchanged. From the
[MakeHuman system assets (CC0)](https://files2.makehumancommunity.org/asset_packs/makehuman_system_assets/makehuman_system_assets_cc0.zip):

| File in the pack | SHA-256 | Use |
| --- | --- | --- |
| `skins/young_caucasian_male/young_lightskinned_male_diffuse.png` | `862a26e335e958b70534cb5f0d7c47ef30ab148a56c42b3e9da969cf76f12963` | Skin image, embedded as a 2048 px JPEG. |
| `eyes/materials/brown_eye.png` | `4659691c7295ad6206c78b003e5fd0e5f91dcd53032fa914a229bb48cabe424b` | Eye image, embedded as a 512 px JPEG. |
| `eyes/low-poly/low-poly.obj` | `783fe1e6331162c876520b4c2bed7a8ca06354ca15497e8ebd68bb1b59f4d3de` | Eyeballs, 172 triangles, bound to the head joint. |

[eyes.jpg](eyes.jpg) is the eye image embedded in both Innerscene files, byte for byte. The Graphics scene
decodes it separately to give the iris the colour of the player's body.

The game tints the skin image by the player's skin tone relative to the image's
mean colour ([character-appearance.js](../../src/wwwroot/js/character-appearance.js)).

### Complexions

The avatar file carries the light skin image. Two more, from the same pack, are fetched only for a profile
whose skin tone is nearer to them, and verified by SHA-256 like the avatar files:

| File | From the pack | Source SHA-256 | Mean colour (sRGB) |
| --- | --- | --- | --- |
| in the avatar file | `skins/young_caucasian_male/young_lightskinned_male_diffuse.png` | listed above | 217, 157, 129 |
| [skins/medium.jpg](skins/medium.jpg) | `skins/young_asian_male/young_lightskinned_male_diffuse3.png` | `f50016a5507fc687dc8df06599c8ea48de950cd185de33a71cafc1319ddab4d5` | 195, 147, 124 |
| [skins/dark.jpg](skins/dark.jpg) | `skins/young_african_male/young_darkskinned_male_diffuse.png` | `e3f0dbb634e4c68561338f0087f7a122444e84ec56df102212f1222aa12e4d50` | 96, 64, 46 |

Each is the 2048 px image converted with `convert IMAGE.png -quality 88 -sampling-factor 4:2:0 NAME.jpg`.
The mean colour is sampled at the body's texture coordinates. The game picks the image whose mean is nearest
the profile's tone and tints it relative to that mean. To add one, convert it, measure its mean and list it
with its SHA-256 in `SKIN_IMAGES` in [character-appearance.js](../../src/wwwroot/js/character-appearance.js).

### Eyebrows, eyelashes and hair

| Files in the pack | SHA-256 | Use |
| --- | --- | --- |
| `eyebrows/eyebrow001/eyebrow001.obj`, `.mhclo` and `eyebrow001.png` | `88b13146395133f3901715e11706cdfd293e5d6087ad7c5e01efe1485a26b513`, `54c8892c2ba577f4152d779ce1f20f7cd323beb8cbd9cb701796165c221b4f5b`, `9940f7d0b1b223709a19b05156ba6f6e9e4dbdbced02d7574f4d51d72c58967b` | Eyebrows, 192 triangles, grey 256 px image. |
| `eyelashes/eyelashes01/eyelashes01.obj`, `.mhclo` and `eyelashes01.png` | `f78f5b93fea1946fcae103d32c4f082dd9612a1ec2e7e2f90b03ebe59b0baf20`, `5a86b29c15649273d723084954b7fa7bf199112571d4f58539b46734d397ee6b`, `4b69c0fff2648874460e9caf80c31413c444218a5c50afebc425aeaa65484a35` | Eyelashes, 368 triangles, 256 px image. |
| `hair/short02/short02.obj`, `.mhclo` and `short02_diffuse.png` | `48f979114adfa712165a69cc55c45a70831af1fb3cba8e2a89120f0c87407b64`, `625736cdb73e6d094df6e5a2df18f371781f1d2cd37b0ae15795c5d7051c3ec2`, `47fe33831a3929567c733356dd66243116e05df2ace1f884ddca0080b728229f` | Short hair, 3,344 triangles, grey 1024 px image. |

A part's OBJ is only its authoring pose, at its own scale. Its `.mhclo` file places
each vertex on MakeHuman's base mesh
([base.obj](https://raw.githubusercontent.com/makehumancommunity/makehuman/master/makehuman/data/3dobjs/base.obj),
CC0, SHA-256 `8e761e6624b8f54536409135d1636da63b32486a90d4897f84e121d144f6fb4c`), and
`avatar-part` applies it. The body's head is slightly larger than the base mesh's, so
`--clearance` lifts vertices that would sink into it. Every part follows the head joint.

```bash
gray() { convert "$1" \( +clone -alpha extract $3 \) \( -clone 0 -alpha off -colorspace Gray -normalize \) \
  -delete 0 +swap -alpha off -compose CopyOpacity -composite -resize "$4" "$2"; }
gray short02_diffuse.png hair.png "" 1024x1024
gray eyebrow001.png brows.png "-evaluate multiply 2.6" 256x256
convert eyelashes01.png -resize 256x256 lashes.png
part() { dotnet run --project tools/Ultima.Tools -c Release -- avatar-part "$@" --base base.obj; }
part in.glb brows.glb --name avatar-brows --mesh eyebrow001.obj --fitting eyebrow001.mhclo --texture brows.png --clearance .0008
part brows.glb lashes.glb --name avatar-lashes --mesh eyelashes01.obj --fitting eyelashes01.mhclo --texture lashes.png
part lashes.glb out.glb --name avatar-hair --mesh short02.obj --fitting short02.mhclo --texture hair.png \
  --alpha mask --cutoff .12 --roughness .55 --clearance .004
```

The hair and eyebrow images are grey: the game draws them in the profile's hair
colour. The eye image keeps its brown iris; at load the game recolours its saturated
pixels with the profile's eye colour and leaves the white of the eye and the pupil.

To rebuild, reduce the source body in Blender 4.5 LTS: import the GLB with
**Merge Vertices** on, add a Decimate modifier in Collapse mode with Triangulate
on and a ratio of 32,000 over the triangle count, apply it, shade smooth, and
export the mesh and armature as GLB without animations. Welding on import joins
the texture seams. Without it the two sides of each seam are reduced apart and
the skin shows hairline cracks, as the previous 18,000-triangle body did.

```bash
convert young_lightskinned_male_diffuse.png -quality 88 -sampling-factor 4:2:0 skin.jpg
convert brown_eye.png -background white -alpha remove -resize 512x512 -quality 90 eye.jpg
dotnet run --project tools/Ultima.Tools -c Release -- avatar-body "assets/characters/$asset" body.glb "$build_dir/body-$asset"
dotnet run --project tools/Ultima.Tools -c Release -- avatar-face "$build_dir/body-$asset" "$build_dir/$asset" \
  --skin skin.jpg --eyes low-poly.obj --eye-texture eye.jpg
```

`avatar-body` replaces only the body surface and matches joints by name.
`avatar-face` rebuilds the body normals, embeds the skin image and adds the
eyes; it refuses a file that already has them. The eye mesh is in decimetres
from MakeHuman's origin: `--lift` (0.846 m) and `--forward` place it.

### Cloth surface

`avatar-fabric` gives the garments texture coordinates and a cloth normal map; it needs no input image.

```bash
dotnet run --project tools/Ultima.Tools -c Release -- avatar-fabric "assets/characters/$asset" "$build_dir/$asset"
```

Each garment is unwrapped as tubes, in metres: the torso around the body's vertical axis, each sleeve around
its arm and each trouser leg and boot around its leg, by the joint a vertex follows most. A tube closes where
a garment has a seam: under the arm, inside the leg and down one side of the torso. The patterns are generated
by the tool, 256 px for 10 cm of cloth: plain weave for the shirt and hood, twill for the trousers and leather
grain for the boots, each with the broad unevenness of worn fabric. The tool refuses a garment that already
has texture coordinates, and the garment bake keeps them.

### Process the fitted assets

The checked-in layered GLBs are the approved source meshes. Edit the shirt
neckline, cuffs, hem or other layers in a glTF editor while keeping the
skin, armature and mesh names. Export as an uncompressed GLB with indexed
triangles. The .NET bake retains the approved base geometry at default
clearance and recalculates the airflow shapes. Optional `--clearance`
adds a small normal offset to the garment surfaces in metres.

```bash
build_dir=$(mktemp -d)
for asset in innerscene-preview.glb innerscene-long-sleeve.glb; do
  dotnet run --project tools/Ultima.Tools -c Release -- garments \
    "assets/characters/$asset" "$build_dir/$asset"
  dotnet run --project tools/Ultima.Tools -c Release -- inspect-rig "$build_dir/$asset"
done
sha256sum "$build_dir"/*.glb
```

The trousers and the shirt hem were fitted to the body with `fit-garments` before the
bake. It moves only the vertex positions and normals of those two garments: the trousers
follow the leg with 1.3 cm of cloth at the knee, 1.7 to 2.0 cm at the calf and thigh and
enough at the cuff to fall over the boot, and the shirt hem sits 7 mm outside the trousers.
Run it on a source garment that still has the loose 3 cm tubes, then bake:

```bash
dotnet run --project tools/Ultima.Tools -c Release -- fit-garments "assets/characters/$asset" "$build_dir/fitted-$asset"
dotnet run --project tools/Ultima.Tools -c Release -- garments "$build_dir/fitted-$asset" "$build_dir/$asset"
```

Running it again on the checked-in files tightens them further; it is not idempotent.

Default reprocessing preserves topology and weights. JSON encoding may
change the file checksum. To ship an intentional change, replace the
checked-in asset and update the expected SHA-256 in
[game-core.js](../../src/wwwroot/js/game-core.js).

The bake adds a compact, opaque linear vertex tint to the shirt, trousers,
and hood. The tint follows the open edges of the rest mesh and multiplies the
player's selected dye. The matte finish and graded edge shading add detail
without changing garment thickness or adding a texture fetch. Meshes with
authored UVs or colors keep their existing surface treatment. The boots use
their original material.

For a new body variant, fit the garment to the full-resolution source
before reducing the gameplay mesh. The original cut, decimation and
cloth experiments are recorded in the [pre-migration asset directory](https://github.com/sufficit/sufficit-game-ultima/tree/397ae58a250b90aec1dddd079832d4aef591d544/assets/characters).

### Validate the fitted shirt

Build the local game with the .NET 10 SDK and `wasm-tools` workload, then
serve the published site from the final command.

```bash
bash scripts/build-models.sh
bash scripts/build-assets.sh
bash scripts/build-terrain.sh
dotnet publish src/Ultima.csproj -c Release -o "$build_dir/release"
dotnet run --project tools/Ultima.Tools -c Release -- serve "$build_dir/release/wwwroot" --port 18568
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

Run the .NET bake with `innerscene-long-sleeve.glb` for this paired
preview. The
[`outfit-preview` scenario](../../tests/WorldCollisionE2E/PlayerOutfitPreview.cs)
checks both URL options and the default shirt fallback.

### Garment motion

The shirt, trousers and lowered hood move independently of the bone
poses. [PlayerOutfit](../../engine/Ultima.Simulation/PlayerOutfit.cs) integrates
fore-aft, lateral and vertical responses with distinct stiffness and drag
per piece. Stride, turns and wind drive the free edges. Jump speed drives
the fabric down at takeoff and up on descent. Touchdown transfers the
fabric's downward momentum into a short rebound. The renderer blends the
[baked offsets](../../tools/Ultima.Tools/GarmentBake.cs) while the shoulders,
waist and hood attachment retain their fit. Ground contact in resting
poses reduces sway and blends a compression shape.

The authoring step adds movement targets to both character GLBs. Use
`outfit-posture` and `outfit-preview` to check airflow in the game. The
RulesSmoke suite checks direction, crosswind, takeoff, descent, touchdown
and return to rest. The offsets approximate cloth with localized morphs
and bounded C# springs. They use the avatar's existing collision and posture
signals.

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
