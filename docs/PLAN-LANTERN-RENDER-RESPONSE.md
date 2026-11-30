# Lantern render response

Avoid frame stalls caused by switching the lantern renderer's light state.
Keep the lighting budget and multiplayer switch behavior. Compare steady
frames and switch frames with the same camera, map and software renderer.

1. Completed. Isolate light binding and shader changes caused by a switch.
2. Completed. Stabilize light bindings and validate normal and crowded layouts.
3. In progress. Publish and verify the switch against the normal frame timing.

Next action: publish and verify stable light bindings during the switch.
