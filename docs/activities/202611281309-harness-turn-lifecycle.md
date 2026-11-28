# Shared NPC conversation turn lifecycle

## Investigation

The game used separate paths for generated and prepared replies. It tracked
whether a reply had already reached IndexedDB with a Boolean that also
represented a revision conflict.

## Changes

Pinned the released Harness 0.2.0 and carried a turn ID from user submission
through route selection, local inference and recording. The game uses typed
outcomes to preserve the draft and avoid appending a conflict to history.
Scripted replies and the journal use the same Harness contract. Game rules
still authorize and confirm garden edits.

## Validation and delivery

- The Release publish resolved Harness 0.2.0. RulesSmoke and all 16 JavaScript
  tests passed. The Brotli-compressed Harness module measured 8,304 bytes.
- Chromium passed the Guardiã dialogue in both local rendering modes and on
  the published build with simulated inference. The scenario verified old
  snapshots, stable IDs, single records and history replay.
- GitHub Pages served `b1363f7bacf89c9913c59fbc93656e0b51732bc3`.
  [Pages workflow](https://github.com/sufficit/sufficit-game-ultima/actions/runs/46163270445)
