# Input and vitality calibrated jump power

1. Complete — Inspect the jump input lifecycle and current player vitality.
2. Complete — Implement bounded jump power and test tap, hold and recovery.
   RulesSmoke, Release builds and both WebGL modes passed. The browser
   measured a 0.60–0.61 m touch tap and a 0.82–0.88 m held pad jump.
   The office table jump and drop still passed.
3. In progress — Publish and verify the input response in the live game.

Acceptance requires short and held presses to produce different jump
heights, bounded vitality-dependent variability, and unchanged horizontal
momentum once airborne. Releasing or repeating the button in the air must
leave the existing ballistic arc intact.

Next action: verify short tap, held jump and office collision on the live build.
