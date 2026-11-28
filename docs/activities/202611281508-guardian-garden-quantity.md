# Clarify the amount of a relative garden edit

## Investigation

The screenshot showed a working CPU connection and a failed request to
raise the lanterns. LFM2.5-350M reproduced it in Chromium against a disposable
garden. The model generated an inspect_scene call with repeated arguments
and an unrelated asset. The turn ended with the generic edit failure.

## Changes

A bare relative adjustment with one known catalog property now asks for the
amount and preserves the draft. It sends no inference request or mutation
for that clarification. The model instructions also ask for missing amounts
and carry the earlier property into a follow-up. A quantified proposal goes
through the existing confirmation and garden editing routes.

## Validation and delivery

- The browser regression initially failed against the previous build. It
  passed after the fix and checked the clarified draft, the exact 30 cm
  tool payload from a simulated model, and no write before confirmation.
- Release publish, RulesSmoke, all 16 JavaScript tests and the Chromium
  test build passed.
- With LFM2.5 loaded, the exact screenshot request reached clarification
  and left the disposable map unchanged. A separate real LFM2.5 run proposed
  adding 1 m. Both lamp heights stayed unchanged through the preview and
  changed only after typed confirmation. The probe compared lantern records
  because unrelated garden updates can advance the global revision.
- GitHub Pages served `7e96e7f8dc48abc320842e6c74d3b6c8b3ca3f51` and the
  published Chromium regression passed. The production garden received no
  edits during validation. [Pages delivery](https://github.com/sufficit/sufficit-game-ultima/actions/runs/46173849330)
