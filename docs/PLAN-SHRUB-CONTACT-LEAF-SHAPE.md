# Preserve leaf shape during shrub contact

Fix the leaf distortion visible when a character crosses a shrub. Keep
individual leaf cards coherent, allow stems to flex, and verify the texture
and recovery in the running game.

1. Completed — Inspect the attached screenshot and the vertex deformation.
2. Completed — Apply coherent leaf offsets and add regression coverage.
3. In progress — Publish the validated build and verify the live crossing.

Next action: publish the validated contact correction and verify the garden crossing.

Release, RulesSmoke and 43 Node checks passed. Chrome WebGL2 main/worker
and WebGPU main verified 706 leaf triangles with shared anchors, compiled
the contact shader, and confirmed pressure rises and recovers with a fixed base.
