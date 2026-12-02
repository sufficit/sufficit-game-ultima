# Push heavy garden objects

## Investigation

Ground dragging already calculated capacity, material friction and slope. The grip projected input onto the line between the player and the load and discarded the forward component. Its collision test kept the load at a fixed angle.

## Changes

The same interaction now accepts push and pull while the load stays on the ground. The C# solver samples the slope in the direction of travel. While pushing it blends toward a forward lean with more extended arms and open fingers.

The solver first attempts translation. On contact it tests two small rotations around the moving grip and checks intermediate oriented footprints along each arc. If both rotations are obstructed, the character and load stop together. The drawing bridge applies the returned position, facing and pose; releasing the load restores its collider and shares its position and yaw through the existing relocation journal.

## Validation and delivery

Release publish, RulesSmoke and 36 Node tests passed. The C# checks cover contact at either tip and a full-width barrier. Chromium exercised the Babylon main-thread and worker paths on level grass and a 10.5% uphill grade. In one second the same 52.8 kg log advanced 0.50 m on nearly level ground and 0.40 m uphill. Separate browser checks verified pivoting, a pinned player/load, release collision and reversal with the same grip. The contact tests used controlled obstacles. Exact palm-to-bark distances were not measured.

[Implementation](https://github.com/sufficit/sufficit-game-ultima/commit/f5a8d424427e0bb5c4819a2d16ed07669b1ea50d) · [Pages workflow](https://github.com/sufficit/sufficit-game-ultima/actions/runs/46934781010)

Verified the public build at f5a8d424427e0bb5c4819a2d16ed07669b1ea50d in Chromium. The obstacle across the entire width stopped both bodies. A narrow obstacle at the outer tip allowed rotation. A separate contact further inboard stopped translation on one tested approach; pivoting depends on the available collision-free arc.
