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
opaque body remains underneath. The shirt uses Margaret Toigo's CC0 Basic
Tucked T-Shirt from the [MakeHuman Shirts 01 pack](https://static.makehumancommunity.org/assets/assetpacks/shirts01.html).
Its original armhole, cuff and collar loops are retained. The Blender fit
extends the hem over the trousers, clears the skin, and transfers the body
weights with a smooth transition across the armholes. An offline corrective
relaxes the sleeve corners in the lowered-arm pose and maps those edits
back to the bind mesh, anchoring the collar and cuff openings. The trousers and boots
use connected cross-sections with the same rig. Airflow moves the shirt hem
and trouser cuffs, and a second morph compresses the back of the fabric
against the floor. The UUID selects garment colors and an optional scarf.

[Innerscene's Human Base Mesh](https://www.innerscene.com/tools/library/3d-parts/human-base-mesh-with-editable-53-bone-rig-8e7c8ab1)
is a CC0 derivative of the MakeHuman/MPFB anatomical base. The source file
`human-base-rigged.glb` has SHA-256
`f3cd655e44af0a79786b1b4349c4acf1ae342fe6bd0d5fc714e68470dea1b429`.
The preview reduces the 107,024-triangle body to 18,000 triangles and adds
5,260 garment triangles while retaining the 53-bone skeleton. The shirt has
2,700 triangles and up to four normalized weights per vertex.

Rebuild with Blender 4.5.3 LTS and Python 3 with NumPy from the repository root. If the result changes,
update its SHA-256 in `loadPlayerSkinPreview` and rerun the renderer checks.
Extract `clothes/toigo_basic_tucked_t-shirt/t_shirt_basic_tucked.obj` from the
CC0 pack. The source shirt OBJ has SHA-256
`22159cf14d1f6831f931b49625f8f7692910bac22499c43466c0b5a2159b4d03`.

```bash
blender --background --python-exit-code 1 --python assets/characters/build_innerscene.py -- \
  human-base-rigged.glb /tmp/ultima-reference-body.glb
blender -t 4 --background --python-exit-code 1 --python assets/characters/fit_toigo_shirt.py -- \
  /tmp/ultima-reference-body.glb t_shirt_basic_tucked.obj /tmp/ultima-shirt.json
python3 assets/characters/layer_garments.py /tmp/ultima-reference-body.glb /tmp/ultima-shirt.json \
  assets/characters/innerscene-preview.glb
bash scripts/build-assets.sh
```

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
