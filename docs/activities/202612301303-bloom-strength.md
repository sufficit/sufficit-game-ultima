# The strength of the glow, in the engine

Step 1 of [three views](../PLAN-VIEW-LEVELS.md): the 3D scene decided how strong the glow around bright surfaces is.

- `WorldLightScale.BloomOf`, in the engine's simulation, gives it from the player's bloom setting: 0.05 at 100%. Same
  value and formula.
- `GraphicsGameScene.Features` only copies it to the renderer, or 0 when the effect is off.
- `WorldLightScaleChecks` adds 1 check.

No behaviour change is intended. Not compiled when this record was written.
