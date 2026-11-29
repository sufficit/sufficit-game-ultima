# Garment reactions

Make loose garment regions respond visibly to movement, wind, takeoff and
touchdown while preserving the fitted silhouette at rest.

1. Done. Inspect the motion and rendering contracts.
2. Done. Implement and test garment reactions in the Release build.
3. In progress. Verify the published build and record delivery.

Next action: verify the GitHub Pages build and check the clothing in both render paths.

Local evidence includes RulesSmoke, all JavaScript tests, a Release publish
and both outfit browser scenarios on the main thread and worker. The GLBs
preserve bind geometry, weights, materials and the compression shape. Both
rebake byte-for-byte and have zero validation errors.
