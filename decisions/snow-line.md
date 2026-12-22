# The snow line follows the land

## Context

The maintainer reported that snow meets bare ground along a straight line: "snow does not settle
in a straight line, there is something wrong with that math". The snow rule (`TerrainPalette.Color`)
placed the line at 8.5 m plus a noise term of at most about 1.6 m, at a scale of 5.5 m, blended
over 1.6 m. Measured with the engine's own noise on 2026-12-22: on the rim 36 m from the spawn the
first snowy altitude varied by 1.9 m (7.2 to 9.1 m), and at 9.5 m the rim was snow all the way
round. From the valley the edge is a level ring.

## Decision

- The snow line is 8.5 m plus a drift, minus bare rock as before. The drift combines a slow noise
  (about 32 m between crests, amplitude 2.4 m) with the ground's own patches (`patch`, 1.3 m) and
  fringe (`fringe`, 0.6 m), clamped to 2.8 m.
- The edge is ragged: the fine grain moves the altitude it tests by up to 0.6 m. Patches of snow
  also lie below the line (up to 2.5 m below it) where the fringe is strong and the ground is not
  bare rock.
- Unchanged: nothing is snow below 4 m, bare rock lifts the line by 1.2 m, the valley floor stays
  bare, the colours and the 1.6 m blend, and the full-snow shortcut from 14 m (the rule alone
  covers everything by 13.5 m).
- Both scenes (Babylon.js and Sufficit.Graphics) read the same palette, so both change.

Measured with the engine's noise on 2026-12-22: the first snowy altitude on the rim varies by
3.9 m (6.2 to 10.1 m); at 9.5 m the rim is snow in 64 of 72 places with 6 alternations along it;
the valley floor has no snow; everything is snow from 14 m.

[Rules](../app/Terrain/TerrainPalette.cs) · [Check](../tests/RulesSmoke/TerrainSnowChecks.cs)
