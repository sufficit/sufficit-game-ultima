# Object contact, boot prints and one switch per effect

## Investigation

On 2026-12-24 the player approved the pace of `40793cf` and reported missing effects: boot prints and contact with
objects. The Sufficit.Graphics scene never called `SetColliders`, `SetStepSurfaces` or `TouchDirtTrack`; only the
Babylon.js scene did. The effects were never ported; the performance work did not remove them. The player also asked
for an individual switch for each effect and saving.

## Changes

- `GraphicsGameScene.Obstacles.cs` registers drawn scenery and placed objects as circles and low step surfaces,
  using `WorldObstacleRules`, whenever the drawn set changes.
- `GraphicsGameScene.Footprints.cs` draws the engine's boot prints within 10 m of the player.
- The Gráficos menu switches dynamic resolution, fog, lantern light, bloom, boot prints, grass, wind and shadows at
  once. Light fog, economical shadows and MSAA need a reload. Defaults keep the previous settings, with prints on.

## Limits

- Dust, grass bending under shoes, yielding shrubs, carrying and dragging, and camera obstacles are still not ported.
- Lantern fog has no switch of its own: the library ties it to the general fog.
- The container has no WebGPU, so the look and the frame rate need the player's GPU.
