# Land on authored furniture

1. [complete] Reproduce the reception table jump on the public build.
2. [complete] Add vertical landing and departure support for authored solids.
3. [in progress] Check the table, low step and posture regressions in both renderer
   paths, publish the Release build and verify the live result.

Acceptance. The avatar clears the coffee table, lands and remains on the
tabletop, can jump from it and returns to floor height after walking off.
The ordinary jump and horizontal collision remain usable.

The public build clears the 0.416 m tabletop vertically and then lands on the floor.
The local table jump settles at the measured tabletop height, and the avatar
can jump again and walk back down.

The initial published pass also showed a late approach reaching Z=4.93
below the tabletop. Landing now uses the horizontal sweep footprint, and
a delayed approach is covered in RulesSmoke.

Next action. Verify both renderer paths on the revised Pages build.
