# WebGL fallback for the model preview

Render the selected game model when WebGPU has no adapter, preserving the
checksum check and model switching.

1. Done. Confirm the adapter failure and locate the existing WebGL loader.
2. Done. Add and build a WebGL preview fallback.
3. In progress. Validate WebGPU and WebGL locally and on GitHub Pages.

Next action: reproduce a null WebGPU adapter and verify both render paths.

The Release build, RulesSmoke and 16 JavaScript tests passed. Chromium
rendered the three assets with WebGPU available and with requestAdapter
returning null. WebGL orbit, zoom, checksum rejection and navigation passed.
