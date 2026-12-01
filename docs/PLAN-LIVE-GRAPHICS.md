# In-game live graphics controls

1. Verified — Locate the game panel, renderer controls, and browser preferences.
2. Verified — Add a translucent graphics dialog and apply render scale, grass density, shadows and FXAA live.
3. Verified — Validate both renderers, preference restoration and keyboard interaction.
4. In progress — Publish and verify the public version.

The scene remains visible and the live controls leave the running world in place.
Startup profiles stay available for changing scene materials and render pipelines.

Next action: verify the graphics popup on GitHub Pages.

The dialog uses a native modal for keyboard focus and a Sufficit Blazor
UI container and controls. The live preferences use versioned browser
storage and honor the previously saved grass density on first use.
Grass density rebuilds the nearby layers through the existing streaming
queue. Manual resolution stays subject to the software and Economy
ceilings. Material and pipeline presets remain startup choices.

RulesSmoke, 43 JavaScript tests and Release publish passed. Desktop
browser tests verified the live 70% resolution, grass preference,
shadow and FXAA changes, unchanged renderer instance, preference
restoration, and Escape returning focus to the canvas in both WebGL 2
rendering modes. A 390-pixel viewport kept the popup within the screen.
