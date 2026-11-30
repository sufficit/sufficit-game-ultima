# Garden wind field

## Investigation

The garden sampled wind at the avatar and passed the same wind strength into
the foliage vertex animation. All instances using the same model and distance
tier shared the resulting motion.

## Changes

- Add a shorter moving gust to the C# wind field and sample each enabled canopy
  at its rooted world coordinates in a single WASM call per simulation tick.
- Drive each canopy's pitch and roll from the local velocity with damping and
  a bounded lean. Preserve yaw, rooted position, and the distance tiers.
- Add **Depurar vento do jardim** under **Painel → Tempo e clima**. The radar
  samples the same field on a world-aligned grid every 9 metres. Arrows point
  downstream, and length and colour indicate speed in metres per second.
- The wind model represents open-air gusts. Aerodynamic shelter and wakes
  from obstacles are outside this field model.

## Validation and delivery

- RulesSmoke passed 368 checks. The JavaScript suite passed 31 tests.
- The terrain WASM build, Release Blazor publish, and repository tool checks passed.
- Local and published Chromium sessions exercised the low-poly garden in a
  worker and the procedural garden on the main thread. In each mode, the
  check confirmed distinct world-space lean for trees in different places,
  changes over time, and radar arrows that appear and disappear with the switch.
- Code commit `3575f76` was confirmed live through the Pages build manifest.
  [GitHub Pages run](https://github.com/sufficit/sufficit-game-ultima/actions/runs/46427784282).
