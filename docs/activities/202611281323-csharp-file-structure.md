# One class per C# file and a 400-line limit

## Investigation

Ultima had C# files containing multiple classes and five above 400 lines.
The previous general file-size policy allowed exceptions for those files.

## Changes

Split class and record declarations while preserving visibility. Nested
classes use dedicated partial files. All C# size exceptions were removed.
RulesSmoke uses the .NET SDK parser to check the repository and includes
regression fixtures for partial types and the 400-line boundary. Ultima
also consumes the published MIT-0 Harness 0.3.0 package.

## Validation and delivery

- RulesSmoke, 16 JavaScript tests and all seven server integration scenarios
  passed. Release builds for the game, browser tests and rig export passed.
- The longest C# source file has 397 physical lines.
- Chromium passed the Guardiã dialogue and history regression with simulated
  inference on published build `244f4fd2c97f122eee4746518746c9d2a016d06b`.
  [Pages deployment](https://github.com/sufficit/sufficit-game-ultima/actions/runs/46164551064)
- RulesSmoke also passed on the subsequent garment-layer commit.
