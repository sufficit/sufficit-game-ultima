# Guardian terrain context

Make the hosted Guardian recognize the existing path, current terrain, placed
object properties and committed nearby edits. Keep observation read-only and
application behind the existing approval workflow.

1. Complete — Share the terrain calculation and include bounded structured observations in the scene and hosted prompt.
2. Complete — Verify current terrain and properties against the game, test the reported request with structured inference and run Release checks.
3. In progress — Push, publish the Run backend and verify the live preview without editing the public garden.

Release integration exercised the reported lighting request with a provider
fixture that reads the trail and current lamp properties. Inspection reflected
a committed paint and elevation change, and the preview preserved the map.
RulesSmoke, JavaScript, terrain WASM build and Release client publish passed.
