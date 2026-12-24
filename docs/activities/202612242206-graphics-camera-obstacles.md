# Camera obstacles in the Graphics scene

## Changes

- The orbit and close cameras stop before the boulders, trunks and placed
  objects that block the player, as in the Babylon.js game. Before, only the
  ground, the tunnels and the walls inside buildings stopped them.
- The camera passes through a scattered pine's crown and stops at its trunk.
- The ray also covers the clearance past the eye, for the ground as well.
- `GraphicsObstacleChecks` covers the ray against a turned and scaled object.

## Pending

- The rock roofs the Babylon.js game adds over closed excavations are not
  camera obstacles here; the tunnel march still applies.
- Not seen on a real GPU, and the cost per frame is not measured.
