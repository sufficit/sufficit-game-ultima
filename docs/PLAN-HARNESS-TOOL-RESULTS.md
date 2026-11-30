# Harness tool results in Ultima

Pilot correlated observations and edit receipts in the Guardiã.

1. Completed. Await and verify the Harness contract and package.
2. Completed. Integrate and test inspection, edit confirmation and replay.
3. In progress. Publish the validated pilot and verify delivery.

Acceptance uses the real host result, preserves explicit player confirmation
and prevents a repeated submission from applying the same edit again.

The Harness 0.9.0 release is vendored from its successful public CI artifact.
Local Release WebAssembly publishing, RulesSmoke, 41 JavaScript tests and all
seven backend integration scenarios passed. The garden scenario checks the
committed lamp value, rejection, identical replay, changed-payload conflict,
and confirmed batch replay. Receipts are bounded to the latest 256 successes
per running world and scoped to the player's session.
