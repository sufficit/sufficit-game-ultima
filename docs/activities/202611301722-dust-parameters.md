# Lighter, configurable footstep dust

## Investigation

The dust emitter placed up to five puffs near the same point on each
contact. The narrow scatter and overlapping alpha made it read as
a single dense cloud around the shoe.

## Changes

- The default particle opacity multiplier is 0.42. The scatter radius
  is 0.38 m, and variation is 0.65. The emitter varies the number, lift,
  lifetime and position of its puffs. The ground elevation is sampled
  at each displaced origin, including on slopes.
- The browser exposes `game.dust.get()`, `game.dust.set(options)` and
  `game.dust.reset()`. They apply to new emissions and persist per browser.
  The three parameters and their ranges are in [World usage](../USAGE-MUNDO.md#garden-footstep-dust).
- The particle pools keep their existing limits. Local wind still carries
  the dust, and heavy rain suppresses it while boot tracks remain active.

## Validation and delivery

- RulesSmoke, all 44 JavaScript tests and Release publish passed.
- Chromium WebGL main and worker runs measured the default alpha range
  0.112–0.191, randomized groups of puffs and displacement aligned with
  the wind. Setting intensity to zero suppressed new emissions. Setting
  spread and variation to zero produced repeatable origins and lifetimes.
  Heavy rain suppressed emissions even at max intensity.
- The [Pages deployment](https://github.com/sufficit/sufficit-game-ultima/actions/runs/46504038626)
  served build `d5c1464`. The deployed renderer matched the committed
  script. The live WebGL worker produced seven randomized groups and a
  mean wind-aligned velocity of 1.22 m/s with 2.6 m/s at the HUD.
  Muting and heavy rain each produced zero new dust emissions.
