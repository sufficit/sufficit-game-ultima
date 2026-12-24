# Dust settings in the Graphics scene

The default renderer now follows the player's saved dust settings (`game.dust`), which only the Babylon.js game read.

- The page sends the saved settings when the scene starts and again on each `game.dust.set` or `reset`.
- `GraphicsGameScene.Dust.cs` clamps them and hands them to `WorldFootsteps` (spread, count) and `GraphicsStepDust`
  (opacity, lifetime).
- Only a settings change edits the five shared dust materials; playing still never does.

Not ported: the daylight tint the Babylon.js sprite applied; this scene lights the puffs instead.

Validation: pending. The GitHub workflow compiles it and runs the unit checks; the look on a real GPU has not been seen.
