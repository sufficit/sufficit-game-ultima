# Keep Guardian quantity replies on the verified edit flow

## Investigation

After the Guardiã asked for the amount, the screenshot showed the reply
“1 metro” followed by a claim that the poles had increased. The browser
regression reproduced the text-only model result without a proposal.

## Changes

The clarification retains the catalog property and direction. The browser
resolves a quantity-only reply into a structured proposal, rejecting
incompatible units. It still waits for explicit approval before sending the
existing garden tool. A successful application message requires a positive
game receipt. Its details come from the API response.

## Validation and delivery

- The browser regression failed on the previous published client. It passed
  locally with the supplied false model text, an incompatible unit, a one
  metre proposal and explicit confirmation.
- Release publish, RulesSmoke and all 16 JavaScript tests passed.
- A disposable loopback garden with LFM2.5 loaded replayed the exact two
  messages. The preview made no model call and left both lanterns unchanged.
  Typed confirmation raised both poles by 1 m and preserved intensity.
- Chromium passed the regression on published build
  `805f26fa4f08c81af1ec0b1e4073d3330975f3ab`.
  [Pages delivery](https://github.com/sufficit/sufficit-game-ultima/actions/runs/46174665382)
