# Guardian tool argument reader

The garden now uses Harness 0.5.0 to read tool arguments. Scene inspection,
clarification, proposal validation and repair selection all require a JSON
object. Valid objects still go through the existing game rules and
confirmation.

Release publish, RulesSmoke and all 16 JavaScript tests passed. The Chromium
fixture fed the game malformed JSON and a valid JSON array. Each got one
regeneration and no write. It then confirmed a valid lighting proposal.
The browser regression passed locally and against the published Pages build
`eeb1ff36e16697e027817b332c5f1264702bfff6`.
[Pages run](https://github.com/sufficit/sufficit-game-ultima/actions/runs/46271470959)
