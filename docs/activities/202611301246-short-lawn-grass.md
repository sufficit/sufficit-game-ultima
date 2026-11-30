# Short lawn grass trial

## Investigation

The requested reference was [tevy Cattail Shoreline Strip v1](https://tevy.dev/models/cattail-shoreline-strip).
Its pinned LOD2 is a 1,838-triangle CC0 GLB. The source catalog hash matched the
download. The first eight columns of its texture atlas contain the leaf blades,
so the runtime uses those columns and retains the original alpha cutout.

## Changes

- Keep the 724 leaf triangles and tighten the horizontal reach of each connected
  blade around its base. Fit the source to overlapping, jittered 1.55 × 1.05 m
  strips. Each strip is seeded to a tip height of 0.05–0.10 m in world units.
- Follow the local terrain slope, keep the existing painted grass mask, and use
  the shared directional wind and rain wetness. Blend the strip layer with
  shorter procedural grass that continues beyond the detailed range.
- Stream tile meshes to a distance of 8 m in normal quality and 5.5 m in Economy.
  Increase strip count with the existing density setting.

## Validation and delivery

- Release publish, RulesSmoke and 36 JavaScript tests passed.
- Chrome WebGL2 on main and worker, including Economy on main, verified the
  cutout texture, shader, tip heights, wind, wetness and distant coverage.
- Chrome WebGPU on main and WebGL2 on main with Very Dense passed the same
  rendering and weather checks.
- In a local WebGL2 worker test with a stationary default camera, three
  3-second samples measured GPU frame medians of 6.26–6.55 ms and p95 of
  8.00–8.78 ms. The previous release measured 6.48–6.70 ms and p95 of
  8.06–8.70 ms in the same session. Results are specific to that test machine.
- [GitHub Pages run 46453329021](https://github.com/sufficit/sufficit-game-ultima/actions/runs/46453329021)
  published commit `9934ad0da0a6d7f809a3c100170954e0388d2e64`. Production
  `build.json` and the served GLB hash matched. Browser checks passed on
  production in WebGL2 main, worker, and Economy.
