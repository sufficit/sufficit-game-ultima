# Lift, carry and put down garden objects in the Graphics scene

Port of the lifting half of `game-carry.js` to C# for the default renderer. The engine rules (`WorldCarry`,
`WorldAssetPhysics`) are unchanged; the scene supplies geometry, the arm pose and the shared record.

- R, the gamepad's RB or a click outside the build tools lifts a loose object or uproots a plant; R or RB puts it down.
- An uprooted plant carries its clod of earth and leaves bare soil, which shrinks with world time.
- Putting an object down sends the same `relocate` command the Babylon.js scene sends.

Not ported: dragging objects too heavy to lift, and the palm contact that goes with it.

Validation: pending. The engine could not be compiled on the authoring machine (memory limit), so the GitHub
workflow compiles it. The pose and the look on a real GPU have not been seen.
