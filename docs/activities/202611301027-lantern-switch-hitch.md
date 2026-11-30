# Lantern switch hitch

## Investigation

A lantern interaction fetched the full map. A changed revision caused the
renderer to replay the terrain journal and rebuild touched chunks. Periodic
character snapshots also fetched full maps even after the placement had
already been applied. In a Chromium SwiftShader probe of a garden with 34
terrain edits, three full map applications took 1,881 to 2,457 ms each.

## Changes

The client consumes contiguous placement customization events directly.
It accepts the renderer's explicit acknowledgment and rejects stale snapshots.
A missing revision or a renderer failure recovers through a full map.
Periodic snapshots keep character and job information current, and request
the map when the server advertises a revision the renderer has yet to apply.

## Validation and delivery

- Release publish, RulesSmoke, 31 JavaScript tests and seven server integration
  scenarios passed.
- Chromium used the published build `3575f76e0fa4b7e58dfffd8105e0d59a632eaa5c` with an isolated API in both
  rendering modes. The keyboard and a second session toggled the same
  lantern without another map download. A deliberately omitted event recovered
  through the next periodic snapshot.
- The direct placement application took less than 1 ms with the matched
  baseline build and the updated client scripts. The same map and switch
  sequence on the published game also took less than 1 ms per placement
  application. The longest interval between frames dropped from
  2,469 ms on the original path to 306 ms on the published build.
  These frame measurements used software rendering.
  [Pages delivery](https://github.com/sufficit/sufficit-game-ultima/actions/runs/46427784282)
