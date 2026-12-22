# A stand-in body from the first frame, and a snow line that follows the land

Recorded on 2026-12-22 in America/Sao_Paulo, at `main` `db83582`. It is the delivery record of
[the stand-in body decision](../../decisions/stand-in-body.md) and [the snow line
decision](../../decisions/snow-line.md).

## Investigation

- On loading the published game (the Sufficit.Graphics scene) the maintainer saw "a pin that has
  nothing to do with what it should be" in the place of the avatar, instead of the final avatar at
  a lower quality. Read in `GraphicsGameScene.Player.cs`: the scene drew a bare 1.7 m capsule and
  gave the player a body only when the verified `character.villager` package arrived. The page
  starts that download after the engine is up (`Index.razor`: `Models.LoadAllAsync` follows
  `StartEngineAsync`), so the capsule stayed on screen for the first seconds. Remote players were
  a capsule until `character.wanderer` arrived. The Babylon.js scene never shows one: its
  JavaScript prototype humanoid stands in from the first frame.
- "Snow does not settle in a straight line": read in `TerrainPalette.Color`. The line was 8.5 m
  plus a noise term of about 1.6 m at a scale of 5.5 m. Measured with the engine's own noise: on
  the rim 36 m from the spawn the first snowy altitude varied by 1.9 m, and at 9.5 m the rim was
  snow all the way round. From the valley the edge is a level ring.

## Changes

- `engine/Ultima.Terrain/Graphics/GraphicsStandIn.cs`: a humanoid built from the villager's
  measurements with six-segment spheres and no shoulder caps. The player's uses the player's own
  resolved body and the villager's colours; a remote player's uses the default body and the
  wanderer's colours.
- `GraphicsGameScene.Player.cs`, `.Characters.cs`, `.Remotes.cs`: the player gets its rigged body
  (the stand-in on the anatomy rig) in the first frame, a remote player a rigged stand-in body. The
  verified package replaces the body when it arrives; a body profile that arrives first rebuilds
  the stand-in. The capsule meshes and their materials are gone.
- `app/Terrain/TerrainPalette.cs`: the snow line follows a broad drift (about 32 m between crests),
  the ground's patches and fringe, with a ragged edge and patches of snow below the line. Both
  scenes read the palette, so both change.
- `tests/RulesSmoke/TerrainSnowChecks.cs` (five checks) and `StandInBodyChecks.cs` (five checks),
  wired in `Program.cs` and `RulesSmoke.csproj`.
- `decisions/stand-in-body.md`, `decisions/snow-line.md`, `docs/PLAN-GRAPHICS-RENDERER.md` and
  `docs/README.md`.

## Validation and delivery

- The whole engine (268 source files) and the two new check files were compiled with the C#
  compiler directly, with the SDK's source generators: no errors. `dotnet publish` and
  `RulesSmoke` as a whole were not run in this container, whose memory limit stops every build.
- A bench of the compiled scene, without a renderer: it constructs with the stand-in player (one
  character, 20 meshes under the player, on the anatomy rig) and steps 60 frames; the villager
  package replaces the body (21 meshes); a remote player joins before the wanderer package and is
  drawn; the wanderer and the Guardian arrive (four characters); a body profile rebuilds the
  player; the remote player leaves. The ten new checks pass in the same run.
- Not verified: the look in a browser with a real GPU, where this container has no WebGPU adapter.
  The maintainer plays and judges.
