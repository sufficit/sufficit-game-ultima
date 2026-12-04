# Graphics player avatar

Checkpoint 5 of [the renderer plan](../PLAN-GRAPHICS-RENDERER.md), recorded on 2026-12-04 in America/Sao_Paulo.
The maintainer asked to port everything ("porte tudo") after the avatar had waited on a decision about overlap with
the sessions working on the office cast. This record covers the player's dressed avatar on the Graphics path. The
checkpoint stays open for the items under [Limitations](#limitations).

## Investigation

The Babylon.js game dresses the player with `character-skin-preview.js` (326 lines). It loads the verified Innerscene
GLB, retargets 53 bones from the procedural rig, aligns the feet, blends postures and authored clips, curls fingers,
keeps the arms clear of the body and dresses the outfit with `character-appearance.js`.

While this work waited, the office cast sessions had already brought the same GLB and skeleton to the Graphics scene
(`GraphicsCastSkin`, `GraphicsGameScene.CastSkin.cs`). They load the same file and verify the same SHA-256
(`112a8adc…09ce8`). The player therefore reuses that skeleton and its retargeting instead of porting
`character-skin-preview.js` from scratch. The work adds what only the player needs: the anatomy drivers, the skinned
gait, the feet, the postures and the authored clips.

## Changes

| Commit | Change | Files |
| --- | --- | --- |
| `fb97673` | The player wears the dressed avatar. The cast skeleton is driven by the player's rig, the outfit comes from the identity (`PlayerOutfit.CastColors`) and the complexion and hair come from the resolved body. `models.status` reports `skinPreview` (`loading`, `ready`, `error`). The page sends `game.player.uuid` as the `identity` world kind. | `GraphicsGameScene.PlayerSkin.cs`, `Index.GraphicsRenderer.cs` |
| `3b47df3` | Skinned gait. The rig keeps the anatomy packet's `chest`, clavicles and wrists, adds a pelvis joint, and applies frame values 46 to 57 (pelvis yaw and roll, sway, chest yaw and roll, head yaw, clavicle yaw and roll, elbow and wrist pitch). Feet are aligned with the engine's leg solve (`SolvePlayerSkinLegs`), a port of `fitLegs`. The skin is scaled by the body height instead of the cast's fixed 1.75 m. | `GraphicsCharacterRig.Skin.cs`, `GraphicsPlayerFeet.cs`, `GraphicsCastSkin.cs` |
| `0735718` | Postures. `BlendPosture` mixes the engine's posture frame into the torso, shoulder, elbow, hip and knee pitches. `PlaceSkin` places the skeleton for crouching, crawling and lying. The skeleton is retargeted upright first and then tilted, so the previous frame's lying pitch is not cancelled joint by joint. | `GraphicsCharacterRig.Skin.cs`, `GraphicsGameScene.PlayerSkin.cs`, `GraphicsGameScene.Jump.cs` |
| `fc51a13` | Authored poses (dance, gestures, crouched idle, getting up). The skin's bind rotations go to the engine (`SetSkinBindRotations`). Each joint turns toward `PlayerAuthoredLayers` by the pose, arm or leg weight. Legs are posed after the ground solve. | `GraphicsPlayerPoses.cs`, `GraphicsCastSkin.cs` |
| `2594ef9` | Digging and gathering start through `BeginPlayerAction`. The dressed avatar plays the authored clip and uses its duration. | `GraphicsGameScene.Actions.cs` |
| `4cbd9f9` | Garments. Adds the `?outfit=hoodie` and `?outfit=long-sleeve` variants from their verified file (`innerscene-long-sleeve.glb`, SHA-256 `49a6fb66…8b3c`). The hood shows only for the hoodie. The complexion image nearest the body's tone (light in the file, or the verified medium or dark JPEG) is tinted relative to its mean, as the cast already did for the light one. The garment morph weights from `PlaceSkin` apply to the shirt, trousers and hood: the cloned meshes now keep their morph targets. Some outfits wear a scarf (`PlayerOutfit.Select` flag, none with the hoodie): a collar on the chest bone and a loose end that hangs in gravity space and swings with the engine's scarf angle. | `GraphicsCastSkin.Garments.cs`, `GraphicsPlayerScarf.cs`, `GraphicsGameScene.PlayerGarments.cs`, `GraphicsCastSkin.Appearance.cs`, `GraphicsGameScene.CastSkin.cs` |
| `2d5186d` | Finger curls, arm clearance and the supine rest fit. `GraphicsPlayerFingers` ports `bindFingers`: the curl axes are measured in the bind pose from actor-space joint positions, with the gait's six finger angles from the character frame. `GraphicsPlayerArms` sends the torso and arm joints to `CorrectPlayerArmClearance` during authored poses and keeps the hand's orientation. `GraphicsPlayerRest` sends the joints' world positions to `SolveRestFit` while lying, applies the returned world turns (mirrored on Z) to the spine, neck, head and hands, and resets the neck every frame. | `GraphicsPlayerFingers.cs`, `GraphicsPlayerArms.cs`, `GraphicsPlayerRest.cs`, `GraphicsGameScene.PlayerSkin.cs` |
| `0216090` | Documentation only. The plan had reached 411 lines on `main`, over the 400-line rule. The delivered terrain slices moved to [an activity](202612041900-graphics-renderer-terrain.md). | `docs/` |

### Decisions

- **Rotation convention.** The authored clips and the engine's bind composition use the rotations Babylon.js reads
  from its skeleton. Babylon.js keeps the glTF skeleton mirrored on Z and decomposes that mirrored matrix with a
  negative Y scale. The converter in `GraphicsPlayerPoses` therefore mirrors on Z and then applies a half turn about
  X, and the same step converts back. This was derived from how both renderers decompose matrices and was not
  measured against a Babylon.js frame. The dance looked coherent in a capture, but no numeric parity check exists.
- **Identity.** The outfit follows `game.player.uuid`, the identity the Babylon.js game passes to
  `ChoosePlayerOutfit`. The complexion and hair come from the body (`HumanoidBody.Skin`, `Hair`), as on the Babylon.js
  path.
- **Natural gait.** `UseNaturalGait` is called when the avatar binds, as when Babylon.js binds its skin.

## Validation and delivery

Each commit was validated with a Release AOT publish (terrain worker and Blazor page with `-p:UltimaAot=true`).
The site was served locally with a loopback API server, Chromium ran with a real GPU
(`--enable-unsafe-webgpu --enable-features=Vulkan --use-angle=vulkan`, AMD RDNA 2), and RulesSmoke passed with
`TODOS OS TESTES PASSARAM`.

| Run | Babylon.js | Graphics |
| --- | --- | --- |
| `backpack` (worker) | passed | passed |
| `graphics-host` (with `outfit=long-sleeve` since the garments) | | passed: waits for `skinPreview == ready`, crouches with C, lies down with Z, stands up from both, dances with G, then walks to the Guardian, talks, edits, collects and cycles the camera views |
| `graphics-game` (worker) | | passed. After `4cbd9f9` it failed once on the other session's new check "the authored lawn covers the near garden" (`36ce965`) and passed after rebasing onto their follow-up `96b1a8e` |
| `input-devices`, `world-undo`, `tunnel` (worker, `ULTIMA_RENDERER=graphics`) | | passed. `input-devices` had failed before because it waited for `skinPreview` |
| `camera-views` (worker, `ULTIMA_RENDERER=graphics`) | | failed with `ReferenceError: game is not defined` in the first batch of this session. The plan records a pass on both renderers through another session's selection path. The difference was not investigated. |

Captures from the last runs, local and not committed:

- Walking: `/home/hugodeco/.cache/light-caps/walk.png`
- Close view: `/home/hugodeco/.cache/light-caps/view-close.png` (after `4cbd9f9`: long sleeves and the scarf collar)
- Crouched: `/home/hugodeco/.cache/light-caps/posture-crouch.png`
- Lying: `/home/hugodeco/.cache/light-caps/posture-prone.png` (after `2d5186d`: on its back, hands beside the head)
- Dancing: `/home/hugodeco/.cache/light-caps/pose-dance.png`

The first lying capture showed the avatar still upright. The skeleton was retargeted after the tilt, so the joints
undid it. `0735718` fixed the order, and the second capture shows the body on the ground.

Published state: nothing from this record was checked on GitHub Pages. The Babylon.js renderer is still the default
(`index.html`, meta `ultima-renderer` = `babylon`).

### Operational notes

- Run batches as user systemd units (`systemd-run --user …`). Batches started with `setsid nohup` outlived the
  session and corrupted later AOT builds in the shared worktree.
- Delete `engine/Ultima.Terrain/obj/Release/net10.0/wasm` and `src/wwwroot/terrain-wasm/_framework` after an
  interrupted AOT build. Otherwise the worker fails with a Mono assertion and falls back to the main thread.
- A `git stash` during a running batch changes the sources under the build. Stop the batch first.

## Limitations

- Finger curls, arm clearance and the rest fit are ported. They were checked only through the `graphics-host` run
  (lying and dancing) and its captures, not numerically. The lying capture shows the body flat on its back with the
  hands raised beside the head. Whether Babylon.js shows the same hands was not compared.
- Garments: the eye colour tint is not ported. It recolours the iris pixels of the eye image and needs image
  decoding, which the scene does not have. Covered skin is hidden by the cast's shared `Prepare`. The cast still
  shows the hood material in the shirt colour if a cast file ever carries one, because the `outfit-hood` slot now
  maps to the shirt.
- Carry poses and palm contact (`game-carry.js`, `game-palm-contact.js`) and the crowd (`game-crowd.js`) still exist
  only on Babylon.js.
- Remote players and the companion keep the procedural body. Only the player and the office cast wear the skin.
- No frame-by-frame comparison with Babylon.js was made for the gait, the postures or the authored poses.
