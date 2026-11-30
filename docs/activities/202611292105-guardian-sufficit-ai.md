# Use Sufficit AI for the Guardian by default

## Investigation

The active Run backend already used the dedicated Sufficit AI preset via
the OpenAI-compatible chat API. Its credential is a namespace secret.
Two live, no-edit dialogue turns confirmed that the backend actually
calls the provider and retains follow-up context. The existing Run
release and configuration were sufficient for this change.

## Changes

The Guardian defaults to hosted inference and requests previews with
server-side conversation context. The game still validates edits and
applies them only after player approval. Replies remain available in the
browser transcript. The `guardian=local` query option preserves the local
qualification path, with no automatic activation for default dialogue.

## Validation and delivery

- Release WebAssembly publish, RulesSmoke, 22 JavaScript tests, seven
  server integration scenarios, and the local opt-in browser regression
  passed.
- The real backend proposed two blue `#0000FF` edits in 824 ms on a
  follow-up. The preceding light-green request produced `#00FF00` in
  753 ms. Both requests were previews and the map stayed at revision 61.
- Chromium against the published revision `dec6649` verified a hosted
  proposal while CPU was reported ready. The request was preview-only and
  allowed server-side history. No production edit was submitted.
  [Pages delivery](https://github.com/sufficit/sufficit-game-ultima/actions/runs/46326460747)
