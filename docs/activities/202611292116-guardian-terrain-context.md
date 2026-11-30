# Give the Guardian current terrain context

## Investigation

The hosted assistant saw placed objects and their properties, but the
procedural main path was missing from its scene observation.

## Changes

The API and game compile the same terrain and surface-material code. The
read-only garden scene gives the hosted model sampled points along the main
trail and its sides, nearby elevation, slope, material and committed terrain
operations. It keeps current object properties and filters out edit author
metadata. Plans still require player approval before any write.

## Validation and delivery

Release integration checked the trail, existing lamp properties, paint and
sculpt changes and unchanged map revision for a preview. Seven server
integration scenarios, RulesSmoke, Node tests and Release WASM builds passed.

Run deployed the backend from `84c2c04` as release
`a711075dfe1ae7466f0ffaafffe5ab5308ee7c7a9fb82a575edbab149241be26`.
The rollout reused the existing world volume and provider settings.
The original deployment strategy was restored after the server was healthy.

The model saw nine trail samples, five nearby samples and six surface
edits. The reported request yielded four structured lantern placements in
5.3 seconds and identified the two existing lamps. The map revision stayed
at 61. The free-text reply disagreed with two of the structured coordinates.
The structured actions remain the basis for preview and approval.
Chromium passed on the published client at `84c2c04`.
[Pages delivery](https://github.com/sufficit/sufficit-game-ultima/actions/runs/46327469463)
