# Contact-pivot release gate

## Investigation

The Pages replay reached the off-centre grip and failed in the main-thread renderer. The preceding CI runs had also failed in that replay. The ordinary current AOT build passed locally, and delaying the next draw by 900 ms after staging the grip reproduced the click failure. The preceding revision's local AOT attempt timed out before the HUD loaded.

## Changes

The fixture now waits for Babylon to finish rendering after it stages the off-centre grip and before it projects a click or tap. That ties the input coordinates to a rendered camera view instead of a 200 ms sleep. The replay retains all of its collision, grip, movement and palm assertions.

## Validation and delivery

Release publish, RulesSmoke, 44 JavaScript tests and the Guardian turn acceptance passed locally. Chromium passed all six AOT cases and all six cases with the injected draw delay.

[Pages](https://github.com/sufficit/sufficit-game-ultima/actions/runs/47152535620) deployed commit `1d9d309aee11ef351da2411dc7b7222e3edb5182`. The [public site](https://sufficit.github.io/sufficit-game-ultima/) served that revision, and its six cases passed in Chromium across the main-thread and worker renderers. Both measured turns of about -19.38° and +19.56°, with zero yaw in the centred case.
