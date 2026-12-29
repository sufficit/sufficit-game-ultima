# Licenças e proveniência dos assets 3D

## assets/glb/*.glb — modelos low-poly CC0

Todos os modelos abaixo são **CC0 (domínio público)**, do autor **Quaternius**
(quaternius.com), obtidos via [Poly Pizza](https://poly.pizza) (espelho por modelo,
com licença declarada na página). Uso comercial permitido, sem atribuição exigida;
creditamos mesmo assim por cortesia.

| Arquivo | Modelo original | Página de origem |
|---|---|---|
| `glb/flora.flowers.glb` | Flowers (7 tufos) | https://poly.pizza/m/NBUxHir6FJ |
| `glb/flora.mushroom.glb` | Mushroom | https://poly.pizza/m/db1tjMhmiA |
| `glb/flora.fern.glb` | Fern | https://poly.pizza/m/jqcanvH7D6 |
| `glb/prop.log.glb` | Wood Log with Moss | https://poly.pizza/m/nwsYvcI0bC |
| `glb/prop.stump.glb` | Tree Stump with Moss | https://poly.pizza/m/nFvEbUX6LE |
| `glb/flora.pine.glb` | Pine (alternativa low-poly) | https://poly.pizza/m/79gmlLnweB |
| `glb/scenery.grass2.glb` | Grass (alternativa low-poly) | https://poly.pizza/m/Db4UVcNWnF |
| `glb/rock.boulder2.glb` | Rock Large (alternativa low-poly) | https://poly.pizza/m/d2VWOdthtR |

Pacote de origem: *Stylized Nature MegaKit* / *Ultimate Stylized Nature Pack*
(quaternius.com, licença CC0 anunciada na página do pack).

O catálogo servido (`src/wwwroot/assets/assets.json`) é gerado por
`scripts/build-assets.sh` com o SHA-256 de cada GLB — o cliente recusa bytes
que não conferem com o hash do catálogo.

## Models authored in this repository with Sculta

Each `glb/<id>.glb` with a matching `sculta/<id>.sculta` is original work exported from that source:
the barrel and the models of the base garden. They use no third-party model. See [the Sculta guide](../docs/USAGE-SCULTA.md).

## src/wwwroot/js/vendor/babylonjs.loaders-9.36.0.min.js

Cópia vendorizada (pinada) do loader glTF oficial do Babylon.js, versão 9.36.0
(a mesma do core carregado via CDN no `index.html`), baixada de
`https://cdn.babylonjs.com/v9.36.0/loaders/babylonjs.loaders.min.js`.

- Licença do Babylon.js: **Apache License 2.0** (https://www.apache.org/licenses/LICENSE-2.0).
- SHA-256: `c20deb85772d2f7ba0b70ccae74a79a6fe0b0d6b7eaba4721154a808929cfee7`
- SRI (sha384, aplicado na injeção em `js/game.js`):
  `OXd9U4rMASknPaxNfNxZEGFw9NDqAW2RISOw9OBdTcMureZGhfxRzaKspEgn8D+L`

Vendorizar (em vez de CDN sem versão) garante que o arquivo é exatamente este,
auditável no git, e continua disponível mesmo se o CDN mudar.


## src/wwwroot/terrain/*.webp — materiais do terreno

`grass.webp` e `dirt.webp` foram geradas para o Ultima com OpenAI ImageGen a
partir de descrições originais de grama curta e terra compactada. As imagens
ortográficas foram convertidas em WebP sRGB de 256 × 256 para publicação.

## Humanoid reference

The [procedural humanoid reference](characters/README.md) is original Ultima
work and uses the [repository MIT license](../LICENSE).

## Authored humanoid motion

The compact animation data in [PlayerAuthoredWalk.cs](../engine/Ultima.Simulation/PlayerAuthoredWalk.cs)
and [character-rest-pose.js](../src/wwwroot/js/character-rest-pose.js) is adapted
from the CC0 Universal Animation Library packs by Quaternius. The full source
GLBs are development inputs and are absent from the web build.

| Source pack and clip | Local source file SHA-256 | Adaptation |
| --- | --- | --- |
| Universal Animation Library Standard, `Walk_Loop` | `69591853d817488edaa8fd9bf8fc1d821eaeaf789f8627b3cd23b41c4ed67997` | Centered upper-body and pelvis curves sampled around the foot contact phase. |
| Universal Animation Library Standard, `Crouch_Idle_Loop` | `69591853d817488edaa8fd9bf8fc1d821eaeaf789f8627b3cd23b41c4ed67997` | Actor-space joint rotation deltas exported by `export-poses` into [PlayerAuthoredPoses.CrouchIdle.cs](../engine/Ultima.Simulation/PlayerAuthoredPoses.CrouchIdle.cs). The legs keep the game's contact solve. |
| Universal Animation Library Standard, `Dance_Loop` | `69591853d817488edaa8fd9bf8fc1d821eaeaf789f8627b3cd23b41c4ed67997` | Same export into [PlayerAuthoredPoses.Dance.cs](../engine/Ultima.Simulation/PlayerAuthoredPoses.Dance.cs), with the pelvis translation. |
| Universal Animation Library Standard, `Crouch_Fwd_Loop` | `69591853d817488edaa8fd9bf8fc1d821eaeaf789f8627b3cd23b41c4ed67997` | Same export into [PlayerAuthoredPoses.CrouchFwd.cs](../engine/Ultima.Simulation/PlayerAuthoredPoses.CrouchFwd.cs), blended in while walking crouched. |
| Universal Animation Library Standard, `Idle_Talking_Loop` | `69591853d817488edaa8fd9bf8fc1d821eaeaf789f8627b3cd23b41c4ed67997` | Same export into [PlayerAuthoredPoses.IdleTalking.cs](../engine/Ultima.Simulation/PlayerAuthoredPoses.IdleTalking.cs). |
| Universal Animation Library 2 Standard, `Idle_FoldArms_Loop` | `8cee20ab1bc55130092447e810e26df22dd2803eccc54f52137a7d54d7ab88a8` | Same export into [PlayerAuthoredPoses.IdleFoldArms.cs](../engine/Ultima.Simulation/PlayerAuthoredPoses.IdleFoldArms.cs). |
| Universal Animation Library 2 Standard, `Idle_No_Loop` | `8cee20ab1bc55130092447e810e26df22dd2803eccc54f52137a7d54d7ab88a8` | Same export into [PlayerAuthoredPoses.IdleNo.cs](../engine/Ultima.Simulation/PlayerAuthoredPoses.IdleNo.cs). |
| Universal Animation Library 2 Standard, `Yes` | `8cee20ab1bc55130092447e810e26df22dd2803eccc54f52137a7d54d7ab88a8` | Same export into [PlayerAuthoredPoses.Yes.cs](../engine/Ultima.Simulation/PlayerAuthoredPoses.Yes.cs). |
| Universal Animation Library 2 Standard, `Farm_Harvest` | `8cee20ab1bc55130092447e810e26df22dd2803eccc54f52137a7d54d7ab88a8` | Same export into [PlayerAuthoredPoses.FarmHarvest.cs](../engine/Ultima.Simulation/PlayerAuthoredPoses.FarmHarvest.cs), played for the gather action. |
| Universal Animation Library 2 Standard, `Farm_PlantSeed` | `8cee20ab1bc55130092447e810e26df22dd2803eccc54f52137a7d54d7ab88a8` | Same export into [PlayerAuthoredPoses.FarmPlantSeed.cs](../engine/Ultima.Simulation/PlayerAuthoredPoses.FarmPlantSeed.cs), played for the dig action, legs included. |
| Universal Animation Library 2 Standard, `LayToIdle` | `8cee20ab1bc55130092447e810e26df22dd2803eccc54f52137a7d54d7ab88a8` | Opening supine pose layout, refit to contact points on the dressed Innerscene mesh. |
| Universal Animation Library 2 Standard, `LayToIdle` (clip) | `8cee20ab1bc55130092447e810e26df22dd2803eccc54f52137a7d54d7ab88a8` | Exported by `export-poses` into [PlayerAuthoredPoses.LayToIdle.cs](../engine/Ultima.Simulation/PlayerAuthoredPoses.LayToIdle.cs) and played when standing up from lying on the back. |

## MakeHuman skin and eyes

The player avatar embeds a skin image, eyes, eyebrows, eyelashes and hair from the
[MakeHuman system assets](https://files2.makehumancommunity.org/asset_packs/makehuman_system_assets/makehuman_system_assets_cc0.zip),
released as CC0 in September 2020 by Data Collection AB, Joel Palmius and Jonas Hauquier.
Files and checksums are listed in the [character assets guide](characters/README.md#body-surface-skin-and-eyes).
The parts are placed with MakeHuman's CC0 base mesh. The [complexion images](characters/skins) come from the same pack.

## Cattail Shoreline Strip

[tevy Cattail Shoreline Strip v1](https://tevy.dev/models/cattail-shoreline-strip)
is released under [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/).
The original [LOD2 GLB](https://tevy.dev/models/cattail-shoreline-strip/v1/lod2.glb)
is stored as `glb/flora.lawn-strip.glb` with SHA-256
`70e4519c416e75b1588684b54c0d3ea823417febafe540e8ef15025732edbdbd`.
The garden keeps the leaf-blade columns of the atlas and fits overlapping strips to 1.55 × 1.05 m and a seeded tip height of
0.05–0.10 m, applying the original cutout texture and the world wind field.

## Lawn surface

`src/wwwroot/terrain/lawn.webp` uses the color map from [ambientCG Grass 004](https://ambientcg.com/view?id=Grass004),
released under [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/).
The 1K JPG was resized to 512 × 512 pixels and encoded as WebP.
The original 1.4 m repeat is preserved in the ground shader.

## Bilberry Bush

The garden shrub uses [tevy Bilberry Bush v1](https://tevy.dev/models/bilberry-bush),
released under [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/).
Both GLBs are unmodified. The renderer assigns their gameplay scale and
preserves the original leaf cutouts.

| Repository file | Source | Triangles | SHA-256 |
|---|---|---:|---|
| `glb/scenery.bush.glb` | [Pinned LOD1](https://tevy.dev/models/bilberry-bush/v1/lod1.glb) | 2,834 | `e957f8745408d2e48ce08f2fc1924ffc1929c2352aef545acd8101b4f238c3a1` |
| `glb/scenery.bush-lod2.glb` | [Pinned LOD2](https://tevy.dev/models/bilberry-bush/v1/lod2.glb) | 88 | `3b2ada45e35a8b644ad2d74fb4e7fb871ea7029aa283edd050538dd5d64b34ce` |

`foliage/bilberry-veins.webp` is the 512 × 512 color atlas of that LOD1 model with leaf veins multiplied into the
color (`scripts/bake-shrub-veins.cjs`); the cutout alpha is unchanged.

`src/wwwroot/terrain/path-stony.webp` uses the diffuse map from
[Poly Haven Stony Dirt Path](https://polyhaven.com/a/stony_dirt_path) by
eye-candy.xyz (CC0). Ultima uses a 512 × 512 WebP and the source's 2.2 m tile
size for the compacted soil, pebbles and leaf fragments.
