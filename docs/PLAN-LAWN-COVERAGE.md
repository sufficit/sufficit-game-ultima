# Continuous garden lawn coverage

Use the player's screenshot as the baseline. Make grass-painted terrain read
as continuous short turf at gameplay distance. Preserve path and excavation
masks, support both renderers and keep near geometry responsive to weather.

1. Completed — Inspect the ground and blade layers and verify a lawn material.
2. Completed — Integrate the lawn, compare gameplay captures and run checks.
3. In progress — Publish and validate the live garden.

Next action: push the validated Release and check the live garden.

Local evidence: matched gameplay captures show continuous coverage and dirt in
the path. Release publish, RulesSmoke and 37 Node checks passed. Chrome loaded
and rendered the lawn shader in WebGL2 main/worker and WebGPU main.
