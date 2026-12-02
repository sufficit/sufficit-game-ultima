# Palm contact on ground loads

## Investigation

The drag animation previously set shoulder, elbow and finger angles without a target on the drawn object. In the 52.8 kg log scenario, solving only the arms still left one hand about 17 cm from the bark during a pause.

## Changes

At grip time C# finds the closest point on the scaled triangles to each shoulder and stores it in the object's local coordinates. The renderer transforms both anchors with the load after its movement and rotation. The C# solver estimates how far the torso needs to bend, then uses the measured arm segment lengths and the existing two-bone solver on the final drawn pose. Out-of-reach targets clamp to the available arm span. The contact point on the hand is halfway from the wrist to the middle knuckle.

The optional Controls and Help switch displays the measured palm centres in cyan, their surface targets in amber, and the two residual distances in centimetres. Releasing the load clears the diagnostic meshes. Only the ground-load interaction uses this correction. Measurements describe the palm centres and the geometric surface; individual finger pressure and penetration are outside this check.

## Validation and delivery

Release publish, RulesSmoke and 36 Node tests passed locally. Regression checks cover scaled triangle interiors, edges, degeneracy and centimetre units. In Chromium the real panel switch enabled the overlay and both main-thread and worker renderers completed push, tip pivot (about 23 degrees), pause, pull with the same grip, and release. Each test sampled both palms every simulation frame. A public-build check used the same scenario with a controlled obstacle and the game's own log mesh.

Implementation commits are 4de4250 and ebbd349. The default Babylon renderer was exercised. No reference-GPU frame-time benchmark was taken.

The first production pass exposed about 8 cm of residual on the current log shape. Rebuilding the local model and asset catalogs reproduced it. Commit 65bba78 queries the near side below the crown and moves the visual pelvis forward and down before planted-foot IK. This avoids selecting one high knot for both palms, preserves the original collider and arm lengths, and lets the torso close the remaining reach.

Production build 65bba78298f5b359f850a7a2c0134cc2b3cdd540 passed the replay at the fixed garden location (-20, -0.5) with a controlled tip obstacle and unrelated nearby props excluded. Both browser paths sampled 112 frames each. Maximum palm-centre residual was below 0.001 cm, including the 22-degree turn and reversal. At another site the log correctly held contact but a turn was not observed. Locally the scenario also passed on a 10.5% grade. Local diagnostic-on CPU timing with the release assets measured a median of 0.2 ms and p95 of 0.3–0.6 ms per contact update, excluding the initial mesh query.

[Verified Pages run](https://github.com/sufficit/sufficit-game-ultima/actions/runs/46941533395)
