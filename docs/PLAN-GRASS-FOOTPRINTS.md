# Lawn density and foot pressure

Increase default lawn density. Feet in contact with garden terrain compress the
lawn, and wet grass takes longer to recover. Keep the effect bounded and support
both Babylon rendering backends.

1. Completed — Identify the shared grass renderer, weather and character rigs.
2. Completed — Add tracked foot pressure, density and regression checks.
3. In progress — Verify visual behavior and performance, then publish and check Pages.

Next action: verify grounded footsteps and recovery in both rendering backends, then deploy.

Local evidence: Release terrain and game builds, server integration build,
RulesSmoke and 37 Node tests passed. Chrome WebGL2 main/worker and WebGPU main
confirmed that actual footsteps accumulate and recover in the pressure texture.
