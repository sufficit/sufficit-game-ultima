# Push and pull heavy garden objects in the Graphics scene

Port of the dragging half of `game-carry.js` and of `game-palm-contact.js` to C# for the default renderer. The engine
rules (`WorldDrag`, `WorldPalmContact`, `WorldSlidingPalmContact`) are unchanged.

- A loose solid object too heavy to lift is gripped with the carry command; the same command releases it.
- Forward pushes, backward pulls, sideways moves the grip along the face; a click on the object aims the grip.
- Releasing a moved object sends the same `relocate` command as putting one down.
- The drawn arms and spine are aimed at the surface points the engine finds.

Not ported: the palm distance and impact markers, a diagnostic overlay of the Babylon.js scene.

Validation: pending. The engine could not be compiled on the authoring machine (memory limit), so the GitHub
workflow compiles it. The pose and the look on a real GPU have not been seen.
