# In-game live graphics controls

## Investigation

Reducing the whole scene made it difficult to isolate which graphics
settings affected quality and frame rate. The existing presets choose
materials and the render pipeline when the scene starts. Resolution,
grass density, shadows and extra FXAA can be applied to the active scene.
The Cinematic preset kept its five contact-shadow passes when the switch
was off. At night solar shadows were already disabled, and nearby lawn
and procedural grass lacked the shadow receiver flag.

## Changes

- The **Gráficos** button in the game panel opens a translucent native
  modal with a Sufficit Blazor UI container and controls. The scene keeps
  rendering while the modal captures input. Escape closes the dialog and
  returns focus to the game.
- Live controls set resolution to automatic, 100%, 85%, 70% or 55%,
  select one of three grass densities, and toggle shadows and FXAA.
  The manual resolution respects the Economy and software-rendering
  ceilings. Grass density rebuilds nearby tiles through the existing
  streaming queue. FXAA applies to both camera views.
- The C# settings use versioned browser storage, restore on startup,
  and read the legacy grass density when no live preferences exist.
  **Restaurar ajustes** applies and saves the default values.
- The existing startup profiles have a dedicated section with an
  explicit reload action for the graphics context, materials and render
  pipelines. The [player guide](../USAGE-JOGO.md#graphics-settings)
  describes both kinds of settings.
- The shadow switch gates projected shadows and all five Cinematic
  SSAO passes. It preserves direct lighting and the post-process order
  when re-enabled. Nearby grass receives shadows, and the cascaded
  map follows the active camera.

## Validation and delivery

- Release publish, RulesSmoke, 43 JavaScript tests and the Guardian
  acceptance scenario passed locally.
- Chromium with WebGL 2 verified the worker and main-thread renderers.
  Both kept the same renderer instance through changes and restored the
  preferences after a reload. The 70% setting produced a 700-pixel render
  buffer in a 1000-pixel viewport at DPR 1. The browser smoke also checked
  both cameras for FXAA, toggled shadows, and used Escape to return focus
  to the game.
- At 390 CSS pixels with touch enabled, the menu opened the graphics
  dialog within the viewport. Restoring defaults replaced the custom
  preferences in browser storage.
- In both render modes, the same nearby grass tile regenerated with
  6,100 vertices at Normal density, down from 7,400 at Dense. The active
  startup profile changed only after the explicit reload.
- The Cinematic check exercised daylight, night, and perspective mode
  in Chromium WebGL 2 on both render paths. Disabling shadows stopped
  shadow-map rendering and the SSAO prepass, with direct sunlight
  intensity unchanged. Re-enabling restored the effects in order without
  recreating the renderer. The fix was committed as `9a97106`.
- GitHub Pages served `9a971066efb9888aee127eee1d8911d746098357` after
  [the successful workflow](https://github.com/sufficit/sufficit-game-ultima/actions/runs/46559898496).
  The public browser checks repeated the Cinematic shadow and general
  graphics popup scenarios in both render modes.
