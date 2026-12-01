# Player balance through turns

1. Verified — Measure the feet, torso and arms on changes of direction.
2. Verified — Correct the visual recovery while preserving collision and support.
3. Verified — Verify the corrected turns and impact recovery locally.
4. In progress — Verify the published game.

Acceptance: turns keep the body over a credible base of support, with gradual torso and arm response.

Next action: verify the collision and gait suite against the Pages release.

An unobstructed 90-degree walking turn peaked at 21.1 degrees of forward
torso pitch. The planned swing-foot clearance was triggering the same
reaction as a physical trip. The dressed avatar now redirects the swing
without that reaction. Physical impacts still trigger the recovery solver.

The balance controller now receives the centers of both soles, including
their stance width and orientation. The visual turn response follows the
resolved travel path, with a filtered inward roll and head counter-roll.
The comparable walking turn peaked at 2.1 degrees of forward pitch and
3.8 degrees of inward roll. Diagonal turns, running turns and reversals
kept normal balance in the browser trace.

Release and terrain worker builds, RulesSmoke, 33 JavaScript tests, the
repository tools and the browser suite build passed. The collision and
gait suite passed in main and worker mode. The 90-degree turn kept the
planted foot fixed and avoided the abrupt arm brace. The balance
scenario confirmed that a real impulse can still produce a fall.
