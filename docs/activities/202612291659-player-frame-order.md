# The player's frame order outside the 3D scene

Part of step 1 of the [three views plan](../PLAN-VIEW-LEVELS.md).

## Investigation

The Graphics scene and five RulesSmoke checks each repeated the same order by hand: feet height, horizontal step,
new place, body. A second view would have needed another copy.

## Changes

- `PlayerSession.AdvanceFrame` runs that order. A callback shows the dragged load while the player is still at the
  old place, as before. Without a body step it only moves the player.
- The Graphics scene and four of the checks call it. The replay check keeps the order by hand as its reference.
- Formulas and behaviour are intended to be unchanged.

## Validation and delivery

RulesSmoke compares 600 frames of walking, turning, running and jumping bit by bit against the parts called by hand,
checks when the callback runs, and keeps the zero-allocation budget of the player's step. The replay has no dragged
load. The checks run in CI; this record was written before that run. No frame time was measured.
