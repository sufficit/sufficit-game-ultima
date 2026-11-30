# Airborne player momentum

1. Complete — Trace the C# movement, launch and collision paths.
2. Complete — Conserve horizontal momentum in the air and test jumps, drops and impacts.
   The C# rules and both WebGL browser paths passed. The office jump takes
   off during a moving approach; lateral controls during flight and the
   subsequent drop leave the travel path unchanged.
3. In progress — Publish and verify the live game.

Acceptance requires jump and fall trajectories to ignore directional input
until landing, while facing and pose remain controllable. The collision solver
must still stop motion against obstacles.

Next action: publish and verify the office jump and drop on the live build.
