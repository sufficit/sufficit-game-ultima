# Blazor startup recovery on Pages

## Investigation

The reported document imported a fingerprinted .NET loader that returned
404. The current Pages import map pointed to a different fingerprint.
A Chromium test reproduced the mismatch by serving the obsolete import map.
The WebAssembly bootstrap's inner platform task raised an unhandled rejection
while the public startup promise stayed pending.

## Changes

Ultima starts Blazor through its own bootstrap. Startup failure requests
one cache-busted document at the same route, with the existing query and
fragment. The recovery marker is removed after a successful start. A
second failure shows the retry link. The platform listener handles only
the startup error while Blazor is starting.

## Validation and delivery

- Release publish, RulesSmoke, and all 20 JavaScript tests passed.
- Chromium reproduced the exact missing loader on `/graphics/` and
  recovered to the WebGL preview. With both documents pointing to the
  obsolete runtime, recovery stopped after two document requests and showed
  a manual reload link. Route options and fragment survived both cases.

- GitHub Pages published build `164cfbbfaa428a961d690d69042d07bd3c9d163f`. Chromium passed both fault-injection scenarios against the published preview. [Deployment workflow](https://github.com/sufficit/sufficit-game-ultima/actions/runs/46323752597).
