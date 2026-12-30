# The look of the guide's ring and the stone lantern's light, in the engine

Step 1 of [three views](../PLAN-VIEW-LEVELS.md): the 3D scene decided the size and colour of the ring that marks the
guide's place, and the colour of the light a stone lantern gives.

- `WorldGuide` holds the ring's width, thickness, sides and glow; `WorldLantern` holds the light's colour. Same values.
- `GraphicsGameScene.Characters` and `GraphicsGameScene.StoneLanterns` only draw them.
- `WorldTalkChecks` adds 2 checks and `WorldLanternLightChecks` adds 1.

No behaviour change is intended. Not compiled when this record was written.
