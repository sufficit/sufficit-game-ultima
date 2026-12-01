# Object mass and carrying effort

Estimate each supported object's mass from its declaration and its scaled dimensions.
Apply that mass to the character's lift and movement. Keep the existing garden controls.

1. Complete — Inspect model declarations, scaled bounds and character movement.
2. Complete — Add physical declarations and connect mass to lifting effort.
3. In progress — Verify heavy and light objects in the browser and on GitHub Pages.

Next: push the validated code and repeat representative lifts on GitHub Pages.

The original rocks measure at least 87 cm across in the default garden. Keep those
as heavy obstacles and generate a separate set of stones sized for carrying. The
log bounds include branches and open space, which the declared occupied fraction
accounts for.

Local Chromium confirmed a 34.90 kg log at 73% effort, a 10.66 kg loose stone at 22%,
and a 1.74 kg fern at 4%. A 62.95 kg stump stayed on the ground when the
70 kg avatar tried to lift it. Identical sprint input for 42 simulation frames
covered 2.08 m with empty hands and 0.88 m with the log. RulesSmoke, Node tests,
the WASM terrain and Release application builds, and the browser collision check passed.

Remaining: verify the updated behavior in the published build.
