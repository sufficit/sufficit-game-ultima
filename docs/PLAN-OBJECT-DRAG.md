# Drag heavy garden objects

Keep objects in contact with the ground and derive drag speed from weight, surface
friction and slope. Preserve collision when the object is released.

1. Complete — Trace the carry interaction, movement and contact rules.
2. Complete — Implement dragging and add regression coverage.
3. In progress — Verify in the browser and on GitHub Pages.

Next: push the tested build and repeat the browser validation against GitHub Pages.

Local Chromium passed on the Babylon main thread and Web Worker. Identical input for
60 simulation frames moved the same 52.8 kg log 48 cm on grass with a near-level
support footprint and 33 cm uphill. Stopping input halted the log. Releasing it kept
the new position, restored collision and emitted the existing relocation event.
RulesSmoke, the Node suite, the tools build and Release publish passed.

Remaining: verify the deployed build.
