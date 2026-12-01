# Recover a Guardian turn after a lost storage acknowledgment

Use the Harness commit outcome at the browser adapter boundary. Test a real
IndexedDB write with a withheld acknowledgment and a request that leaves no
record. Verify the original answer or the uncertain state without repeating
inference, writing a second turn, or applying a garden edit.

1. Completed — exercise both faults in Chromium and integrate readonly lookup.
2. Completed — publish Release locally, run RulesSmoke, Node and browser checks.
3. In progress — deliver on main and verify the public Pages build contains the change.

## Investigation

The IndexedDB transaction resolves the JavaScript promise only after commit.
A cancelled or disconnected .NET interop wait cannot establish the outcome.
An IndexedDB abort that reaches .NET remains a definite storage error.

## Changes

Wait up to five seconds for the acknowledgment. On an unconfirmed result,
use the same turn ID in a bounded read-only lookup. A matching saved answer
follows the existing replay path to restore its proposal. An unknown result
keeps the draft and skips automatic resubmission and history writes.
The pinned Harness package is `0.12.0-preview.4` from Harness commit `86d4b99`.

## Validation and delivery

- On base `f2e5916`, Chromium timed out waiting for the unconfirmed outcome
  after the JavaScript acknowledgment was withheld.
- Release WebAssembly publishing, RulesSmoke, 33 Node tests, and the isolated
  Chromium acceptance scenario passed with the change. The browser test
  checked one inference and one save attempt in each case, a saved answer
  with one stored revision, and an unknown outcome with empty history,
  retained draft and unchanged world. The existing concurrent commit and
  lost garden receipt checks passed in the same run.
