# Data-driven local Guardian instructions

## Investigation

The browser previously inferred a missing quantity and parsed the next
player utterance with C# phrase and unit patterns. That tied supported
wording to the client implementation.

## Changes

Moved the local Guardian's instructions, examples, and context headings
to versioned browser data in `src/wwwroot/ai/guardian.json`. The model sees
its transcript and the current garden catalog. It can ask for information
with a structured clarification tool and propose changes with the existing
tool contracts. The client checks action shape before preview. The game
still requires explicit approval and a successful API receipt.

## Validation and delivery

- Release publish, RulesSmoke and all 16 JavaScript tests passed. The
  packaged instruction file matched the source.
- Chromium verified editable instructions, the two-turn exchange with a
  simulated model, rejection of incomplete plans, confirmation and receipts.
- Real CPU probes did not qualify the full exchange. LFM2.5 returned a
  plan with missing fields and Qwen did not finish within the observation
  window. The incomplete plan is included in the browser regression.
  On the final validator, LFM2.5 proposed a scale adjustment with a string
  value instead of asking about pole height. The client rejected the tool.
- GitHub Pages served build `c97099a5633251fa9158cbeeab18d183bdca01c2`,
  including the byte-identical JSON profile. The Chromium regression passed
  against the published site. [Pages deployment](https://github.com/sufficit/sufficit-game-ultima/actions/runs/46176690053)
