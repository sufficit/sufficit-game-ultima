# Foliage visibility in the model preview

## Investigation

Dragging the orbit camera to look at the underside of the pine left its
trunk and branches visible while its canopy almost completely disappeared.
Chromium reproduced the issue in both WebGPU and WebGL. The pine and fern
use thin leaf meshes whose imported glTF materials had the default
single-sided setting.

## Changes

Set `doubleSided` on the leaf materials in the two source GLBs. The flag
lets both renderers draw the foliage planes from either side, as specified by
[glTF 2.0](https://registry.khronos.org/glTF/specs/2.0/glTF-2.0.html#double-sided).
The assets retain their original geometry, textures and alpha blend mode.
The release pipeline regenerates the asset catalog from the corrected bytes.

## Validation and delivery

- The foliage contract tests failed on the old assets and passed on the
  corrected ones. Release publish, RulesSmoke, the repository tool checks,
  and all 22 JavaScript tests passed.
- Chromium with software rendering reproduced the pine issue and showed the
  corrected foliage at the same angle in WebGPU and the WebGL fallback.

- The fern stayed visible across the same orbit in both local renderers.
- GitHub Pages published build `465ba24f1e2385c14131a12caea3dac75f700993`, which includes the fix in `258a75c`. Both published GLBs matched their source SHA-256, and the Chromium orbit checks passed again on the live preview. [Deployment workflow](https://github.com/sufficit/sufficit-game-ultima/actions/runs/46324598884).
