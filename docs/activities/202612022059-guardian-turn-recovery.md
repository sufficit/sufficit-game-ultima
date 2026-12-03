# Guardian turn recovery

## Investigation

Use the released Harness replay result and keep the garden proposal attached
to the turn that committed it. Recover a confirmed edit's receipt without
applying another change.

## Changes

1. Completed. Persist proposal metadata atomically with the conversation
   turn and recover it by turn ID when the Harness returns a replay.
2. Completed. Recover pending proposals and confirmed receipts using the game
   interface. Exercise concurrent submissions and a lost response in Chromium.
3. Completed. Build the tracked backend source with the controlled Run job.
4. Completed. Promote only the release reference with a single-writer handover.
5. Completed. Verify the API, world storage, public Pages build, and receipt recovery.

## Validation and delivery

- Release WebAssembly and ASP.NET builds passed. RulesSmoke, all 46 Node
  tests and seven isolated server integration scenarios passed.
- Chromium forced a competing commit for the same turn and different edit
  arguments. It restored the winner after reload, dropped the successful
  edit response, checked the original receipt and recovered it on reopen
  without another mutation request. The server recorded one revision and
  the lamp changed from 850 to 900 lm. Requests without a game session
  cannot read a receipt.
- Browser recovery is scoped to the game session and existing retained
  conversation turns. The server keeps its existing in-memory, bounded
  receipt lifetime. If a receipt is unavailable, recovery does not submit
  an edit. The local Guardian inference path uses Harness 0.11.0.

## Production verification

- Run built tracked backend commit `aab9117` as release
  `7605ed8c0b5615e74f07e2ed8b76830e20387be25044119f9ee69359264234f9`.
  Promotion replaced the release reference with a Recreate handover and
  restored the original RollingUpdate strategy after readiness. The pod
  template matched the previous one after excluding only the release path.
- The `world-data` PVC UID matched before and after. Public maps were equal
  at revision 85 with 34 edits and 23 objects. The temporary build payload
  was removed and the ConfigMap quota returned to 8.
- Public health returned 200. The receipt route returned 401 anonymously,
  404 with `garden_receipt_not_found` for an unused ID in a temporary game
  session, and 204 for a Pages CORS preflight. The temporary session was
  closed. The successful lost-receipt scenario was exercised in isolated
  Chromium. No production garden edit was needed for the rollout checks.
- The original Pages run was superseded. A later build failed the C# layout
  gate because a HUD test declared two classes in one file. A parallel
  commit fixed that gate at `71429d3`, which contains the Guardian change.
  [Pages verification](https://github.com/sufficit/sufficit-game-ultima/actions/runs/46540298946).
  That run was also superseded by `9d86836`, which still contains
  `aab9117`. The
  [replacement run](https://github.com/sufficit/sufficit-game-ultima/actions/runs/46540607152)
  was active at the last check. The public build endpoint still reported
  `47f2d7b`.
  The replacement was superseded while building. At the final check,
  [Pages run 46541076787](https://github.com/sufficit/sufficit-game-ultima/actions/runs/46541076787)
  on descendant `c6fc078` was active and the public frontend had not
  advanced. The backend checks are complete. At that point the production
  checkpoint awaited a Pages build containing the change.

On December 2, the [public build endpoint](https://sufficit.github.io/sufficit-game-ultima/build.json)
returned `0b0bc24907c17f5bf0d8e01042bb1aadc69a06be`. Git ancestry confirmed
that the deployed commit contains the Guardian change at `aab9117`. This closes
the outstanding frontend delivery check. The receipt replay evidence above
comes from the isolated browser scenario.
