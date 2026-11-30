# Character contact with garden shrubs

Make nearby branches part around character bodies and compress unevenly during
each passage. Hold the base fixed and keep wind and rain composable.

1. Completed — Inspect the existing instanced canopy and avatar transforms.
2. Completed — Add contact, branch variation and recovery, then validate.
3. In progress — Publish and check the interaction in the live garden.

Next action: recheck the merged build, publish it and verify live contact.

Local WebGL2 main/worker and WebGPU main passed the avatar crossing check.
Pressure rose during contact and returned to zero. The shrub stayed in
its original position and rotation. RulesSmoke and 41 Node checks passed.
