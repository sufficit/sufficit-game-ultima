# Shared model response types for the Guardian

## Investigation

The browser emitted one JSON tool envelope. The garden parsed it separately
for scene inspection, proposal validation, repair selection and plain replies.

## Changes

A browser adapter maps the envelope's text and completed tool calls into
Harness 0.4.0 records. The garden keeps argument validation, regeneration,
approval and API writes. Calls keep their original argument string and
optional provider ID.

## Validation and delivery

Release publish, RulesSmoke, and all 16 JavaScript tests passed. Chromium
passed the disposable garden and the preview regression with a simulated
response containing both text and a tool call. The preview did not write
before approval. The same regression passed against the published Pages
build `4fe16d38fdb1a8a3a89f858e12c61a25346a487c`.
[Pages run](https://github.com/sufficit/sufficit-game-ultima/actions/runs/46222502425)
