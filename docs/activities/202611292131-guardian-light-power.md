# Bound Guardian lamp brightness and validate power proposals

## Investigation

Six production lanterns contained both 2,000 lumens and legacy intensity 2.
The browser sent raw intensity 2,000 to both active point lights. The first
hosted probe after guidance was clarified also targeted a flower.

## Changes

The renderer keeps the stored lumen values and maps them to the established
garden exposure range, preserving legacy behavior and 0 lm as off. Explicit
flux takes precedence when a patch contains both power fields. The hosted
preview uses the approval validator and allows one repair when a target or
property is invalid.

## Validation and delivery

Node reproduced the excessive intensity and verified the nominal, mixed,
maximum and off cases. RulesSmoke, all seven server integration scenarios,
the browser test build and Release publish passed. Integration verifies
that a flower included in a lamp proposal is rejected and the repaired
preview leaves the world unchanged.

Chromium on Pages revision `b6ffdd4` measured 2.699 for both existing green
lights, compared with 2,000 before the change. Production Run uses the
backend from `1a8fdc4`. Repeating the power request returned six valid lamp
adjustments from 2,000 to 2,500 lm. The map stayed at revision 71.
The rollout preserved the volume, environment and deployment strategy.
[Pages delivery](https://github.com/sufficit/sufficit-game-ultima/actions/runs/46328826386)
