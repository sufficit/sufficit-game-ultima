# Moving jumps and terrain grade

1. Complete — Inspect the launch, ground velocity and terrain-height paths.
2. Complete — Add bounded launch effects from movement and terrain grade in C#.
   C# rules verify standing, walking, running and signed grades. Release
   builds and the office jump and landing passed in both WebGL modes.
3. In progress — Publish and verify the jump in the live game.

Acceptance compares a standing jump, a moving jump, an uphill jump and a
downhill jump. Button charge and vigor remain part of the launch, and airborne
horizontal momentum, collisions and landing remain governed by the engine.

Next action: verify the published browser build and the office collision regression.
