# Gradual end of the grass in the Graphics scene

## Changes

- Sink the procedural grass and the planted lawn into the ground towards the
  end of their ranges, centred on the player like the tile streaming.
- Use a depth of 0.5 m for grass (blades up to about 0.46 m) and 0.12 m for
  the lawn (blades up to 0.10 m). The Babylon scene shrinks blades instead.

## Pending

- Needs the Sufficit.Graphics package with `Material.GroundCoverRange`
  (library commit 0095bb8). The package references are not updated yet.
- The Babylon scene also shortens the grass inside the lawn range. That
  blend is not ported.
- Not compiled or tested yet. Appearance and GPU cost are not verified.
