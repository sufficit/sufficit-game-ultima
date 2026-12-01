# Advanced live graphics controls

Objective: expose individual graphics settings as levels in the game panel and persist them with the existing preferences.

1. Verified — Map existing renderer settings and their supported live ranges.
2. Verified — Implement saved levels and apply them independently in both render paths.
3. Verified — Verify live changes and compatibility with earlier preferences in the Release build.
4. In progress — Verify the published build.

Acceptance: changes take effect without reloading where the renderer supports them. A control displays a meaningful level and can restore its profile defaults.

Next action: verify the Pages release with the two browser render paths.

The panel offers 20 level controls with grouped sliders. Levels apply on
release, with caps from the graphics device and a profile-default position
where appropriate. Profile and model material selection take effect on
reload. IBL is visible on PBR materials. Shadow distance and cascade count
apply to the Cinematic cascaded shadow map.

Both browser paths verified live shadow maps, independent projected shadows
and SSAO, MSAA, bloom, sharpen, depth of field, FXAA, and rain capacity.
A 30% rain budget limited the system to 156 particles while retaining rain
simulation. Legacy preferences were read, new levels survived reload, and
removing all overrides restored the defaults. Standard also enabled and
removed post-processing on demand in both cameras.

Release builds for the terrain module and game, RulesSmoke, the repository
tools build, and 33 JavaScript tests passed on the rebased tree.
