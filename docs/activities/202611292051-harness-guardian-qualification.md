# Qualify Guardian color changes with Harness 0.7.0

## Investigation

Ran real LFM2.5-350M Q4_K_M inference through the shipped wllama 3.13.0
CPU adapter in Chromium with the worker renderer, in an isolated garden.
The worker's terrain WebAssembly and model assets were built as in Pages.

## Changes

The fixture targets the renderer by URL and can check a change of mind
in the same conversation with `ULTIMA_GUARDIAN_COLOR_FOLLOWUP=1`.
It checks that the map remains unchanged before approval, that only the
expected color is stored after approval and that both rendered lights
use that color. The fixture accepts a color through a structured proposal.

## Validation and delivery

| Instruction profile | Light green | Change to blue |
| --- | --- | --- |
| Published | Correct proposal in 77.9 s. Applied to both lights | Text claimed success in 82.9 s. Zero tool calls |
| Revision instructions and amber example | Correct proposal in 82.7 s. Applied to both lights | Text in 83.3 s. Zero tool calls |
| Revision instructions with explicit structured examples | Correct proposal in 85.7 s. Applied to both lights | Text in 84.4 s. Zero tool calls |

Both experimental profiles instructed the model to generate a new tool
call for revised requests. Neither qualified for the change-of-mind case.
The map still had both lights set to green after the unapproved follow-up.
The published profile remains in use. These measurements cover one model
and browser configuration.

The Release publish, RulesSmoke, 22 Node tests and seven server integration
scenarios passed in this workstream. The browser smoke test passed on live
revision `465ba24` after the package update.
[Pages run](https://github.com/sufficit/sufficit-game-ultima/actions/runs/46324598884)
