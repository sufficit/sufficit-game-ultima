# Grounded grass in Graphics

Correct the detached or buried-looking grass blades on the Graphics path.
Use the visible surface for each blade root and preserve terrain attachment
while the wind bends each blade. Keep one mesh per streamed tile and use the
existing weather and mesh deformation paths.

1. **Complete** — Implement terrain anchoring, chunk refresh and rooted
   wind. Add a regression check for roots on sloped ground and moving tips.
2. **Complete** — Validate RulesSmoke, the JavaScript suite, release publish
   and the Graphics browser paths. Inspect the running scene.
3. **In progress** — Push to main, verify the Pages build and archive this plan.

Next action: verify the Pages workflow and the live Graphics build.
