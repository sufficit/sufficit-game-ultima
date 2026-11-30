# Anchor lawn blades to the rendered terrain

## Investigation

An oblique garden screenshot showed grass silhouettes detached from the ground.
Procedural turf used one analytic surface height for an entire clump. Imported
strips also used a plane extrapolated from the strip center and a common
vertical origin across disconnected blades. Raycasts against the rendered
ground in a sloped area found gaps up to 14.3 cm on procedural blades and 3.1 cm
on imported lawn vertices.

## Changes

- Evaluate the rendered terrain mesh at each grass blade's root. Retain the
  existing surface fallback until the chunk arrives, and invalidate grass
  tiles when new or edited chunk geometry is installed.
- Use a local root on each connected imported blade, slightly below the
  terrain. Reference it under distance fading, wind and foot pressure.
- Cap the low blades' horizontal geometry and narrow the procedural blades
  so they retain the short-lawn scale on slopes.

## Validation and delivery

- Release publish, RulesSmoke and 38 JavaScript tests passed.
- In WebGL2 worker and WebGPU main, raycasts over a rainy slope sampled 420
  roots across the three detail tiers. Every sampled root was seated about
  1.2 cm below the visible surface. There were no shader errors.
- The local keyboard movement test confirmed accumulation and recovery of
  grass pressure after the anchoring change.
- [Pages run 46467587508](https://github.com/sufficit/sufficit-game-ultima/actions/runs/46467587508)
  deployed `8f1fb29b9fb9975ac26665db6673718a7155e006`. Production
  returned the expected build marker. After one main-thread startup timeout,
  the live WebGL2 worker passed the same 420-point terrain check.
