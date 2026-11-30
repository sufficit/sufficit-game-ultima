# Lantern activation

## Investigation

The garden renderer previously applied each saved lantern's light independently
of avatar position. Existing placements had no switch or activation radius.

## Changes

- The lantern model exposes `activationDistance` from 0 to 40 metres and
  `lightEnabled`. Existing placements retain the enabled manual default.
- Manual mode uses the saved switch state. An enabled proximity lamp uses the
  horizontal distance to any known player avatar. Switching it off disables
  its sensor and extinguishes both the point light and emissive glass.
- The garden API and the Guardian's structured plan expose `turn_on` and
  `turn_off` by placement UID. The validated actions save only the switch
  change through the existing placement update mechanism. They preserve the
  configured radius, color, luminous flux and transform.

## Validation and delivery

- The Release WebAssembly publish, RulesSmoke, 26 JavaScript tests and seven
  API integration scenarios passed. The regression tests cover defaults,
  sensor boundaries, a second avatar, persistence, switch behavior, invalid
  radii and actions directed at the wrong model.
- Chromium validated the live Pages build `6b70b19` in both worker and
  main-thread rendering. An in-memory fixture verified the point light and
  glass at the exact sensor boundary, just outside it and in manual mode.
  [Pages delivery](https://github.com/sufficit/sufficit-game-ultima/actions/runs/46331845129)
- Run release `af240a8d28a876dea81ae144e4099ce5a283125f06c3d8c49e37a46f5475c947` uses API commit `324116e`.
  In production the hosted Guardian proposed switching off the light,
  setting a six-metre radius and switching it on. Those requests used
  preview mode and world revision `73` and placements were unchanged.
  The less specific phrase “apague a luminária” still produced a removal
  proposal in testing. “Apague a luz da luminária” selected the switch.
