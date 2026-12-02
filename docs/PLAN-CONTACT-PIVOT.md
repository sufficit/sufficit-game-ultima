# Contact-driven ground pivot
1. Complete — calculate the impact and torque in C# and display the contact in the grip diagnostic.
2. Complete — add a reproducible release-catalog replay; check mirrored impacts, centred blockage, palm errors and frame timing.
3. In progress — publish and verify the delivered build.
Acceptance requires a torque-selected turn, a symmetric stop and measured contact on the published log.

Local Release replay passed all six cases (left, centre, right on main and worker), including restored collisions and reversal below 1 cm palm error. The full frame exceeded 16.67 ms at p95 in these headless trials. RulesSmoke and 36 Node tests passed. Next action is to check the Pages artifact and repeat on the public site.
