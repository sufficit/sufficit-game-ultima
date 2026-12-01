# In-game live graphics controls

1. Verified — Locate the game panel, renderer controls, and browser preferences.
2. Verified — Add a translucent graphics dialog and apply render scale, grass density, shadows and FXAA live.
3. Verified — Validate both renderers, preference restoration and keyboard interaction.
4. Verified — Reproduce the ineffective shadow toggle and trace startup profile dependencies.
5. Verified — Toggle projected and contact shadows together, and let nearby grass receive projected shadows.
6. Verified — Test both renderers in daylight and at night.
7. In progress — Verify the public version.

The scene remains visible and the live controls leave the running world in place.
Startup profiles stay available for changing scene materials and render pipelines.

Next action: confirm that Pages serves the corrected build and run the
browser check on the public URL. Successive pushes to `main` replaced
the earlier workflow runs through Pages concurrency.

The Cinematic profile retained its contact-shadow passes with the
switch off. At night, the world clock had already disabled solar
shadows, so the switch made no visible change. Nearby grass also lacked
the Babylon shadow-receiver flag. Presets choose context antialiasing,
materials, and pipeline setup during startup.

The fix leaves direct lighting intact and disables both the shadow map
and all five Cinematic SSAO passes. The nearby lawn and procedural
grass receive the sun's shadows, and cascades follow the active camera.
In the Release build on WebGL 2, both render modes recorded no new
shadow-map renders with the switch off. The SSAO prepass turned off and
the original post-process order returned on re-enable. The same test
checked ambient occlusion at night and projected shadows in the
perspective camera without recreating the renderer.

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
