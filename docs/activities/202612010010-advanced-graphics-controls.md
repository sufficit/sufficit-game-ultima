# Advanced live graphics controls

## Investigation

The first graphics popup exposed four controls. Profiles fixed the
remaining Babylon settings at boot, which made it difficult to compare
the cost of individual effects in the same scene.

## Changes

- The Blazor graphics popup offers 20 level controls organized by
  terrain, lighting, effects and startup. Sliders apply on release so
  sliders that resize render targets do not recreate them during drags.
- The client validates and stores levels using source-generated JSON
  alongside the original preference fields. Older profiles and grass
  preferences still load. Restoring defaults clears all overrides.
- Grass density, detailed range and distant range update independently.
  The terrain engine validates the ranges in C# so the detail bands
  overlap. Vegetation detail controls canopy updates and shrub LOD.
- Projected shadows and contact occlusion have independent strengths.
  The map resolution and filter are adjustable, and the Cinematic
  cascaded map supports configurable distance and cascade count.
- The render adapters expose MSAA, FXAA, bloom, sharpen, depth of field,
  IBL and a visual rain particle limit. The graphics device caps
  requested levels, and rain only changes the visible particle budget.
- Whole profiles and model material selection still apply at startup.
  Changing only materials preserves the active profile. IBL applies
  to PBR materials.

## Validation and delivery

- Release builds for the terrain module and game, RulesSmoke, the
  repository tools build, and 33 JavaScript tests passed.
- Browser checks covered the worker and main-thread renderers. The
  Cinematic test exercised every slider, independently disabled
  projected shadows and SSAO, set a 156-particle rain budget, restored
  older and new preferences, and verified a material change after
  reloading. The Standard test enabled and detached post-processing
  on both cameras. The 390-pixel popup remained within the viewport.
- Touch changed resolution at a 390-pixel viewport, and the keyboard
  changed grass density with the value exposed to assistive technology.
- GitHub Pages served the verified build `dce864a280cba0425d7086d51890b21bcfafccc8`
  through [the successful release](https://github.com/sufficit/sufficit-game-ultima/actions/runs/46564981516).
  Cinematic and Standard passed their browser scenarios on the public URL.
  The Guardiã acceptance scenario passed as part of the release workflow.
