# Player foot swing

Increase natural walking clearance and drive the unloaded foot as a damped
pendulum about the ankle. Verify that the sole stays fixed on support and
that the existing stride and posture controls still work.

1. Complete — trace the clearance curve, ankle filter and sole contact.
2. Complete — implement active leg lift and passive ankle response.
3. In progress — validate in Chromium, publish and verify production.

Next action: verify the walking and balance scenarios on the public build.

The natural walk target rises from 6.5 cm to about 9 cm for the standard
leg length, with smooth release and landing. The ankle uses 120 Hz gravity,
angular momentum, and the pivot's acceleration. The sole's available
clearance constrains pitch, and planted IK remains authoritative. This
replaces the separate pitch corrections after leg IK.

RulesSmoke, JavaScript tests, Release publish, and the local Chromium
`skin-feet`, `balance`, and `step` scenarios passed in both renderers.

The first production pass reproduced the expected lift but showed that the
toe-up interval could be missed. Advancing the active drive extends the
visible reversal. The refined build passed the three local scenarios in
both modes.
