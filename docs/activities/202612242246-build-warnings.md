# Build warnings in the Pages workflow

## Investigation

The inventory is the publication run
[51677958693](https://github.com/sufficit/sufficit-game-ultima/actions/runs/51677958693) of `main`
(`ca0544c`), every job of `pages.yml`, with the full log of each job (fetched in byte ranges, because
`gh run view --log` cuts each output at 32k characters) and the annotations GitHub attaches to each job.

| Job | Warning | Where | Cause |
| --- | --- | --- | --- |
| build | CA1416 (140 per project, 2 projects: the terrain worker and the game) | `engine/Ultima.Terrain/Graphics/*` | The callers of `BrowserExports` (`[SupportedOSPlatform("browser")]`) are not declared as browser code. |
| build | CS8604 (3), CS8602 (4) | `GraphicsGameScene.Characters.cs`, `GraphicsGameScene.Player.cs` | Body names read from the renderer's nullable `Node.Name`. |
| file-size | Node `ExperimentalWarning` (MockTimers) | `node --test` | Node 22 still labels MockTimers experimental. |
| file-size, build, release-check | git hint about `master` | `actions/checkout` | `git init` finds no `init.defaultBranch`. |
| release-check (garden-mission) | retention above the repository maximum | `upload-artifact` | `retention-days: 7`, the repository allows 5. |
| release-check, package-pages | Node `DEP0005` (`Buffer()`) | `actions/download-artifact@v8.0.2`, bundled `upload-artifact` | Inside the actions. |
| deploy | Node `DEP0040` (`punycode`) | `actions/deploy-pages@v5.0.1` | Inside the action. |

The trimming notice of the publish step ("Optimizing assemblies for size may change the behavior") is an
informational message of the linker, not a warning.

## Changes

- The scene types that call `BrowserExports` declare `[SupportedOSPlatform("browser")]` like it:
  `GraphicsGameScene`, `GraphicsCharacterRig`, `GraphicsPlayerPoses`, `GraphicsPlayerRest`,
  `GraphicsPlayerArms`, `GraphicsPlayerFeet`, and the cast skins they drive (`GraphicsCastSkin`,
  `GraphicsCastStrands`), plus the `GraphicsGame` page that hosts the scene on the main thread. The types only
  run in the rendering worker or in the browser page; the desktop host and the tools compile none of them.
- The player, the Guardian, the wanderer and the remote bodies have fixed names (`PlayerName`, `GuideName`,
  `WandererName`, `RemoteName`). The engine's blink uses the length of the name, so the calls pass the lengths of
  those constants instead of `Node.Name`, and `Rebody` receives the name of the new body. The behaviour is the same:
  the names are the literals the code already created the bodies with.
- `pages.yml` runs the JavaScript suite on Node 24, where MockTimers is stable.
- `pages.yml` sets `init.defaultBranch=main` through the job environment (`GIT_CONFIG_COUNT`), so `git init` in
  `actions/checkout` no longer prints the hint about `master`.
- The screenshot of the first mission keeps `retention-days: 5`, the repository's maximum.

Not changed: the two Node deprecation warnings come from the official actions at their latest releases
(`download-artifact` v8.0.2, `upload-pages-artifact`/`deploy-pages` v5.0.1); the repository cannot fix them.

## Validation and delivery

- Pending: the Pages workflow on the branch `game/build-warnings`.
