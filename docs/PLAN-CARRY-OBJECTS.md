# Carry physical objects

1. Complete — Map garden selection, object transforms and input.
2. Complete — Implement pickup, uprooting, visible carry and placement.
3. In progress — Validate the complete loop and the deployed game.

Acceptance: compatible nearby objects move with the player and can be placed again. Plants can be uprooted. Terrain and collection remain usable.

The garden's ambient objects use stable gatherable IDs. The carry interaction uses R, RB,
or the touch button. It moves the original mesh and rebuilds solid collision on release.
The shared workshop journal continues to own explicitly placed objects. Carry changes
apply to the current garden session.

Next: push the locally verified build and repeat the browser checks against GitHub Pages.

Local validation passed in Chromium with WebGL2. The main-thread test carried a fallen
log while walking, set it on the terrain and restored its solid collider. The worker
test uprooted a fern and set it down with RB. Both preserved the instance ID and placed
the base at the terrain height. RulesSmoke and the Node suite passed.

Remaining: verify the main-branch build on GitHub Pages in both browser modes.
