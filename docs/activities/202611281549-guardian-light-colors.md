# Teach the Guardian to propose emitted light colors

## Investigation

The reported CPU request was “troque a cor das luzes para verde claro”.
LFM2.5 repeated the original request as a clarification with the previous
profile. Adding examples without changing the broad tool schema produced
the same result in the disposable browser fixture.

## Changes

The model receives a color tool whose property choices come from the
current catalog. It proposes the named color as hexadecimal sRGB. The
external instruction profile includes examples that distinguish light
emission, brightness, height and object tint. No player phrase is parsed
or mapped in application code. Approval still uses the existing color
parameter API and displays a successful receipt after application.

## Validation and delivery

- With real LFM2.5 inference, the exact request produced `#90EE90` for
  `prop.lantern/lightRgb`. The two lamps remained unchanged until approval.
  The fixture verified the saved color, preserved height and brightness, and
  saw both emitted lights change in the renderer.
- Qwen did not complete the named-color turn within the 125-second test
  window.
- Release publish, RulesSmoke, 16 JavaScript tests and the local Chromium
  regression with simulated model output passed.
- Published build `dcbd47a2f41e3e16c2b94c4b11a53d4f1570dd7b` served the
  exact profile and passed Chromium with simulated model output.
  [Pages deployment](https://github.com/sufficit/sufficit-game-ultima/actions/runs/46177570749)
