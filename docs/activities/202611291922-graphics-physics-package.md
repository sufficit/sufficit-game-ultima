# Player physics from Sufficit.Graphics.Physics

## Investigation

Ultima kept its own copies of the character physics that
[Sufficit.Graphics.Physics](https://www.nuget.org/packages/Sufficit.Graphics.Physics)
now publishes (checkpoint C12 of the
[Sufficit.Graphics plan](https://github.com/sufficit/sufficit-graphics/blob/main/docs/PLAN-GRAPHICS.md)).
The [player balance](202611280955-player-balance.md) and
[ankle pendulum](202611281303-walking-ankle-pendulum.md) work introduced them.

| Ultima copy | Package type | Notes |
| --- | --- | --- |
| `PlayerSegmentMass` fraction constants and `Segment` sums | `SegmentMassTable.DeLeva`, `CenterOfMass` | Same fractions and centre ratios. |
| `PlayerSegmentMass.Gravity` (9.8 m/s²) | `Gravity.Default` | Same value. |
| `PlayerBalance` integration, profiles and capture point | `BalanceController`, `BalanceProfile`, `BalanceInput` | Same gains for `normal`, `drunk` and `focused`. |
| `PlayerBalance.SupportMargin` | `SupportPolygon.CapsuleMargin` | Same formula. |
| `PlayerLimbPendulums.Joint` | `DampedPendulum`, `PendulumSegment` | Same rod model with the centre at mid-span. |
| 120 Hz accumulators in balance, pendulums and ankle | `FixedStepper` | Same six-step catch-up cap. |

Three differences needed adapters rather than changes in behaviour:

- The game clamps the pendulum height to 0.32–1.4 m, while the package
  clamps to 0.2–2 m. `PlayerBalance` clamps the center height before it
  calls the controller.
- The fall yaw uses the game rig convention, `atan2(-capture.x, -capture.z)`.
  The package reports a heading relative to the center of mass, so
  `PlayerBalance.FallYaw` is still derived from the capture point.
- The limb joints clamp the angle to ±0.2 rad but keep the angular velocity.
  Package joint limits stop the rod, so the joints run without package limits
  and clamp the angle after each step.

The package controller still advanced its stepper while the character was
fallen, which made the rendered lean jitter between the last two steps.
Its disturbance clock also accumulated the float step.

## Changes

- [Sufficit.Graphics `57d7934`](https://github.com/sufficit/sufficit-graphics/commit/57d7934)
  stopped accumulating time while the controller is idle and advanced the
  clock by the double step. The fix shipped in `Sufficit.Graphics.Physics` 1.0.30;
  the `1.*` reference resolved 1.0.32 at delivery, with no later physics changes.
- [Ultima.csproj](../../src/Ultima.csproj), the
  [terrain project](../../engine/Ultima.Terrain/Ultima.Terrain.csproj) and
  [RulesSmoke](../../tests/RulesSmoke/RulesSmoke.csproj) reference the
  package with version `1.*`.
- [PlayerSegmentMass](../../engine/Ultima.Simulation/PlayerSegmentMass.cs),
  [PlayerBalance](../../engine/Ultima.Simulation/PlayerBalance.cs) and
  [PlayerLimbPendulums](../../engine/Ultima.Simulation/PlayerLimbPendulums.cs)
  are now adapters over the package. They keep the game pose channels and the
  existing browser exports.
- [PlayerAnkleSwing](../../engine/Ultima.Simulation/PlayerAnkleSwing.cs) keeps its
  foot model: its rest pose is a horizontal sole and its clearance limit
  changes every frame. It uses the package stepper and gravity.

## Validation and delivery

[PhysicsPackageScenarios](../../tests/RulesSmoke/PhysicsPackageScenarios.cs)
covers three center-of-mass poses, nine balance runs (profiles, impulses,
masses, 30/60/120/144 fps, walking feet, a fall and an airborne case), 240
pendulum frames with clamped joints and 180 ankle frames. Before the
migration, the in-game implementation recorded the
[golden values](../../tests/RulesSmoke/PhysicsPackageGolden.cs) in Debug and
Release. The package-based code reproduces them within 2.4e-7, which is
float rounding. The fall still happens on frame 17 with the same yaw. The
check tolerance is 1e-5. The library test suite passed 259 tests in Debug
and Release, including a new test that freezes the rendered lean.

RulesSmoke passed with package 1.0.32, as did 16 JavaScript tests. The Release
client publish and the terrain WebAssembly build also succeeded.

Delivered in [`237a1be`](https://github.com/sufficit/sufficit-game-ultima/commit/237a1be3ac8f778518b33b33e3020a298f0aea83).
The [Pages run](https://github.com/sufficit/sufficit-game-ultima/actions/runs/46318831599)
succeeded and the [production game](https://sufficit.github.io/sufficit-game-ultima/)
served that build. The browser `balance` scenario passed there in worker and
main-thread modes. The player started `stable` under the `normal` profile with
70 kg, 686 N and the center of mass at 0.866 m. A push under `drunk` ended
`fallen`, with orientation -1.60 rad in the worker and -1.55 rad on the main thread.
