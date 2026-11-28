# Walking clearance and ankle pendulum

## Investigation

The natural walk used a 6.5 cm peak ankle target. Foot pitch followed a
filtered phase curve, with a second leg-pitch correction after leg IK.
The two layers did not share the sole clearance constraint.

## Changes

- Raise the reference walking lift target to about 9 cm and scale it
  within the supported leg-length range. The lift curve rises smoothly
  and peaks slightly earlier in the swing. The leg solver translates the
  raised target into hip and knee flexion.
- Integrate one damped angular response about the ankle at 120 Hz. It
  combines the active pitch target, gravity at 9.8 m/s², and the actual
  ankle's longitudinal acceleration. Clamp toe and heel movement to the
  estimated sole clearance and reset the pendulum at touchdown. Begin
  the active toe-up command sooner to account for angular momentum.
- Route the resulting pitch through the existing leg and obstacle solvers.
  The planted sole remains a constraint. This change uses a clearance
  envelope for the shoe and existing obstacle handling.

## Validation and delivery

- RulesSmoke, 16 JavaScript tests, the terrain build, and Release publish
  passed. C# checks covered smooth lift-off, clearance, contact locking,
  and a rate comparison at 30 and 120 frames per second.
- Chromium passed `skin-feet`, `balance`, and `step` in both local
  renderer modes. The avatar had about 8.8–9.0 cm of observed ankle
  lift in the standard profile and 10.4–10.7 cm in the 1.90 m profile.
  Both soles rotated in both directions relative to their standing angles.
  The initial public build had a brief toe-up interval, which could be
  missed at low render rates. The final drive begins earlier.
- The equivalent main-thread walk probe measured approximately 0.48 ms
  mean before and 0.43 ms after the pendulum change for the animation call, with 1.1 ms p95
  on both runs. This was a short browser probe on one machine.
- Captured a close side-by-side view of the feet in the prior public build
  and the local release candidate.
- Verified commit `bf82c59` on the
  [GitHub Pages deployment](https://github.com/sufficit/sufficit-game-ultima/actions/runs/46162751956).
  The ankle lift and pitch assertions, balance, and obstacle step passed
  in both public renderer modes. The worker's 1.90 m profile exceeded the
  unrelated existing head-height threshold on both live runs (2.53–2.77 cm
  against 2.50 cm), while the same profile passed locally.
