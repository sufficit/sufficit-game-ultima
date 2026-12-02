# Skinned scene cast

## Investigation

Cast members moved and sat using the remote character rig, but only the player displayed the textured Innerscene model. The player's skin pipeline also drives player-specific posture, collision and cloth state.

## Changes

Both rendering paths load the same verified shirt model for the cast. Cast members share its geometry, textures and a palette of materials. Each member has an independent skeleton. Its agent identifier selects skin, hair and clothing colours in the engine. The remote rig drives the skeleton, including the chair offset and the leg and arm angles at a desk. Loading failure leaves the articulated fallback visible.

## Validation and delivery

The Release publish, RulesSmoke and JavaScript suites passed. Synthetic browser runs exercised the main renderer and worker with a working character, a lounge occupant and an attendant. All three loaded the skinned model. The first two sat, stood up for a meeting and were removed with the roster. A close-up in the main renderer showed the textured character seated facing the monitor. Reference integrated GPU performance was not measured.
