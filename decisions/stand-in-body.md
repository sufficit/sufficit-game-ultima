# A stand-in body from the first frame, instead of a capsule

## Context

The Sufficit.Graphics scene (the site's default renderer) drew the player as a bare 1.7 m capsule
until the verified `character.villager` package arrived, and a remote player as a capsule until
`character.wanderer` arrived. The capsule is what the maintainer saw on loading ("a pin that has
nothing to do with what it should be"): the package download starts only after the page's engine
is up (`Models.LoadAllAsync`), so the marker stayed on screen for a noticeable part of the load.
The Babylon.js scene never showed a capsule: its JavaScript prototype humanoid stands in for the
model from the first frame.

## Decision

- `GraphicsStandIn` (engine/Ultima.Terrain/Graphics/GraphicsStandIn.cs) builds a humanoid descriptor
  from the villager's measurements (`VillagerBase`), with six-segment spheres and no shoulder caps,
  so it is lighter than the villager. The player's stand-in is built on the player's own resolved
  body (`HumanoidBody`, with its skin and hair) in the villager's shirt and trousers; a remote
  player's uses the default body in the wanderer's colours.
- The scene gives the player its rigged body in the first frame (`AddPlayer`): the stand-in model on
  the anatomy rig, posed by the engine from the first frame like the villager would be. The verified
  package replaces the body when it arrives (`AddCharacter`, `Rebody`), and the dressed avatar
  attaches to the rig as soon as its file arrives (`PosePlayerSkin`). A body profile that arrives
  before the package rebuilds the stand-in (`SetProfile`).
- The stand-in is not loaded from a package and is not verified by SHA-256: it is compiled with the
  engine, so it needs no trust decision. The package verification and the loader's marker fallback
  for a refused package (`PlaceholderModel`) are unchanged.
- The stand-in is "the final avatar at a lower quality": same build, same colours, same rig. The
  Babylon.js scene keeps its own prototype.

[Rules](../engine/Ultima.Terrain/Graphics/GraphicsStandIn.cs) ·
[Check](../tests/RulesSmoke/StandInBodyChecks.cs)
