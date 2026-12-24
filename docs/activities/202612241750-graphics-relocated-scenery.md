# Moved garden objects in the Graphics scene

## Investigation

The server keeps one `relocate` record per scattered object a player carried away. Only the Babylon.js scene applied
these records (`game-carry.js`). The Sufficit.Graphics scene, the default since 2026-12-19, ignored them, so a moved
object was drawn, and blocked the player, where the scatter had planted it.

`game-core.js` loads only on the Babylon.js path. Moving its per-frame functions to C# would not make the default game
faster, so that measurement was dropped in favour of porting what the Graphics scene lacks.

## Changes

- `GraphicsScatterSet.Relocate` moves a copy in place and keeps its index, resource id and scale.
- `GraphicsGameScene.Relocations` reads the records from the full edit list and from a single op, and remembers them for
  assets that load later. Obstacles are rebuilt from the new places.
- A moved copy stays visible over an excavation, as in the Babylon.js game. A collected copy stays hidden.
- `CameraAndSceneryChecks` covers the place, repeated records, refused ids and the visibility rule.

## Limits

- Lifting, carrying, dropping and dragging still exist only in the Babylon.js scene.
- The bare soil and the root ball of an uprooted plant are not drawn.
- The parsing of the records has no automated check of its own, and the result has not been seen on a real GPU.
