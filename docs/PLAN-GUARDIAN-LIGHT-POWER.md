# Guardian light power

Repair excessive brightening when the Guardian adjusts garden lamps while
preserving existing saved colors, geometry and lumen values.

1. Complete — Verify the provider plan, saved lamp settings and renderer behavior.
2. Complete — Correct lamp power handling, with tests for saved legacy combinations and explicit high lumens.
3. In progress — Validate Release builds, publish and verify the existing garden in the browser without editing it.

The production map showed six lamps with 2,000 lm and legacy intensity 2.
Chromium confirmed the renderer sent raw intensity 2,000 to both active
lamps. The new rendering test reproduced the mismatch and passed after
the fix. Release client and backend, RulesSmoke, Node tests and all seven
server integration scenarios passed, including mixed power fields.
