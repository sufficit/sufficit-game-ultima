# Garment fit and fabric appearance

Improve the appearance of the current player outfits while preserving their
fit and independent motion. Validate the visible result on the same avatar
and check the browser render paths.

1. Done. Inspect existing materials and capture a baseline.
2. Done. Apply the clothing skill to the existing garment assets.
3. Done. Verify the asset and gameplay result in the Release build.
4. In progress. Verify the GitHub Pages deployment and record delivery.

Next action: verify the deployment and both browser render paths.

Local acceptance passed in Chromium on the main thread and render worker.
The GLB validator reported zero errors and the same four and five warnings as
the original files. Base geometry, weights and indices are byte-identical,
and movement target float values are numerically identical. The two exports add
9,332 and 10,308 bytes and rebake byte-for-byte. The same avatar, camera and
office lighting were used for the before-and-after capture, with the same
added fill light in both versions to show the fabric on the dark palette.
