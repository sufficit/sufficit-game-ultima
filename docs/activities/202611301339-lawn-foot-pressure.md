# Lawn density and foot pressure

## Investigation

The garden shares its lawn material across streamed terrain and overlays
decorative blades with local wind and rain wetness. The animating character
rigs expose shoe transforms for the player, the wanderer and remote avatars.

## Changes

- Use Dense for a new or unset preference and keep explicit saved densities.
- Project the lowest point on each nearby animated shoe onto the terrain.
  Feet more than 7.5 cm above or more than 9 cm below the surface are ignored.
  Stamp an oriented pressure patch and refresh it while the shoe is supported.
- Keep the pressure field within about 20.5 m across the player, using a
  128 × 128 byte texture in 16 cm world cells. Sample it up to 20 times per
  second and share it between the grass vertex and lawn fragment shaders.
- Lower blades and tint the ground slightly where grass is compressed.
  A fully compressed cell recovers in 1.6 seconds when dry and up to 6
  seconds when fully wet, once the shoe moves away.

## Validation and delivery

- Release game and terrain builds, server integration Release build,
  RulesSmoke and 37 Node checks passed.
- RulesSmoke verified full recovery, longer wet recovery, airborne rejection
  and retention of footprints in world space as the grid scrolls.
- Local Chrome WebGL2 main/worker and WebGPU main verified pressure texture
  creation, grounded footsteps during keyboard movement and trail recovery.
- In a local heavy-rain run, the grass material became wet and pressure
  remained visible in the field after the dry recovery interval.
- In three 3-second samples with the default view on the same machine,
  WebGL2 worker GPU frame medians were 6.19–6.41 ms, versus 5.77–5.85 ms
  before the pressure field and default density change.
- [Pages run 46463462443](https://github.com/sufficit/sufficit-game-ultima/actions/runs/46463462443)
  deployed `8674892c8cd042dd6d282f0f133d67aec92e83a8`. The live build marker
  and bridge script checksum matched. Chrome WebGL2 main and worker passed
  the footsteps test after one worker startup timeout.
