# Guardian turn recovery

Use the released Harness replay result and keep the garden proposal attached
to the turn that committed it. Recover a confirmed edit's receipt without
applying another change.

1. Completed. Persist proposal metadata atomically with the conversation
   turn and recover it by turn ID when the Harness returns a replay.
2. Completed. Recover pending proposals and confirmed receipts using the game
   interface. Exercise concurrent submissions and a lost response in Chromium.
3. In progress. Run the repository gates, publish the Release build, and verify
   delivery.

## Validation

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

## Production checkpoint

- Frontend source is on main at `aab9117`. The
  [Pages workflow](https://github.com/sufficit/sufficit-game-ultima/actions/runs/46539301402)
  has not yet verified delivery on that revision.
- The public Run API returned HTTP 404 for the new receipt route. The
  authenticated owner status is healthy on the previous backend release.
  The standard Run publisher rebuilds the deployment template. This
  workspace has a custom `world-data` mount and provider configuration.
  Use the established template-preserving backend rollout before signaling
  production completion. No production backend mutation was made.
