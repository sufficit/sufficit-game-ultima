# Camera-prioritized vegetation work

1. Complete — Inspect the grass streaming queue, canopy updates and render budget.
2. Complete — Prioritize visible grass and throttle offscreen canopy animation.
   Release build, RulesSmoke and 46 JavaScript checks passed. Main and worker
   browser runs verified camera reversal and lower canopy work.
   Reusing stationary classifications reduced the instrumented canopy CPU
   average from about 0.10 to 0.05 ms per draw, near the baseline.
3. In progress — Verify camera turns and performance, then publish and check the live build.

Acceptance requires visible grass to take queue priority, background coverage to
remain available on turns, and offscreen wind to cost less without changing
vegetation density, collision, shadow visibility or gameplay.

Next action: publish the visibility budget and verify a fast turn in the live worker.
