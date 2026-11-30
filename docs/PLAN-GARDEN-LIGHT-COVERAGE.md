# Garden light coverage

Keep the garden trail visibly lit by its placed lamps before the player reaches
them. Preserve the existing brightness mapping and saved lamp settings.

1. Complete — Inspect light selection and rendering limits and reproduce the loss of distant light.
2. Complete — Implement stable lamp coverage with bounded per-mesh rendering cost and test it in both browser renderers.
3. In progress — Run Release checks, publish and verify lighting in the live garden without editing it.

The regression reproduced two active lights before the change. In Chromium
with the live map and the candidate scripts, all six lamps lit their
respective terrain chunks in both renderers. In a short headless comparison,
the worker median was 17 ms and the main-thread median was 16.7 ms before
and after. Release publish, RulesSmoke and Node tests passed.
