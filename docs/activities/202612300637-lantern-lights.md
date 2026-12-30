# The engine decides the light of each lantern

Step 1 of [three views](../PLAN-VIEW-LEVELS.md): the 3D scene no longer decides which lanterns shine.

- `WorldLantern` holds one lantern and decides each frame whether it shines and its strength in candela.
- The height, colour and output of the stone lantern moved with it.
- The scene still builds the lanterns and shows the light. `WorldLanternLightChecks` adds 7 checks. No behaviour change is intended.

Not compiled when this record was written.
