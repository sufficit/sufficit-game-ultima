# In-game live graphics controls

1. Verified — Locate the game panel, renderer controls, and browser preferences.
2. Verified — Add a translucent graphics dialog and apply render scale, grass density, shadows and FXAA live.
3. Verified — Validate both renderers, preference restoration and keyboard interaction.
4. Waiting for deployment — Verify the public version.

The scene remains visible and the live controls leave the running world in place.
Startup profiles stay available for changing scene materials and render pipelines.

Next action: verify the graphics popup once GitHub Pages serves a build
that includes `b9106c0`. Successive pushes to `main` replaced the earlier
workflow runs through Pages concurrency. The
[latest tracked run](https://github.com/sufficit/sufficit-game-ultima/actions/runs/46558522869)
includes the implementation. At the last check, Pages still served
`4b02c8c`.

The dialog uses a native modal for keyboard focus and a Sufficit Blazor
UI container and controls. The live preferences use versioned browser
storage and honor the previously saved grass density on first use.
Grass density rebuilds the nearby layers through the existing streaming
queue. Manual resolution stays subject to the software and Economy
ceilings. Material and pipeline presets remain startup choices.

RulesSmoke, 43 JavaScript tests, the Guardian acceptance scenario and
Release publish passed. Desktop
browser tests verified the live 70% resolution, grass preference,
shadow and FXAA changes, unchanged renderer instance, preference
restoration, and Escape returning focus to the canvas in both WebGL 2
rendering modes. The same nearby grass tile regenerated with 6,100
vertices at Normal density, down from 7,400 at Dense. Touch opened the
dialog from the menu at 390 CSS pixels and restored defaults. Changing
startup profile kept the active profile until the explicit reload.
