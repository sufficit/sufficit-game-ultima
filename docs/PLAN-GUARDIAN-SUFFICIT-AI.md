# Guardian on Sufficit AI

Use Sufficit AI as the Guardian's hosted inference provider while local
model qualification is deferred. Keep approval and world writes in Ultima.

1. Complete — Verify the hosted route, provider authentication and Run deployment configuration.
2. Complete — Make hosted dialogue the default, preserve follow-up context and validate preview/approval in Release tests.
3. In progress — Publish and verify the hosted path where a suitable service identity is available. Record any deployment blocker.

The published Run backend already uses the dedicated Sufficit AI preset and
a namespace secret. Two live, no-edit requests confirmed that the backend
retains hosted follow-up context. The release WebAssembly build, RulesSmoke,
JavaScript tests, and seven rebuilt server integration scenarios passed. A
browser test against the existing Run backend verified an unapplied proposal
with the local CPU reported ready.
