# Anchor lawn blades to the rendered terrain

Fix visibly suspended grass on uneven ground. Keep grass density, wind,
foot pressure and collection behavior.

1. Completed — Inspect the reported frame and the generated grass geometry.
2. Completed — Anchor individual blades to the visible ground and test uneven terrain.
3. In progress — Publish and verify the live garden.

Next action: publish the validated build and check the live roots.

Local Release, RulesSmoke and 38 JavaScript checks passed. The uneven-ground
probe measured a 14.3 cm maximum gap in the previous procedural grass.
The replacement had no positive gaps across 420 sampled roots in both
WebGL2 worker and WebGPU main. The walking pressure probe also passed.
