# Gamedev skills read against the engine: jump press buffer and no memory reserved per frame

## Investigation

The maintainer asked on 2026-12-21 to use the skills of
gamedev-skills/awesome-gamedev-agent-skills to improve the engine. The eleven installed skills
(commit `c6ca6c4`) were read and each rule was checked against the code of `engine/Ultima.Terrain`
(259 C# files, 19,071 lines) and of the browser page. The skills are engine neutral; their Godot and
Unity samples were taken as rules, and nothing was added to the project to run them.

| Skill | Rule checked | Finding in the engine |
| --- | --- | --- |
| `input-systems` | A discrete press that arrives slightly before it is legal is kept for a short window of game time | **Not met.** `PlayerPosture.Jump` returned while the character was in the air, so a press made just before landing was dropped |
| `performance-optimization` | The steady-state frame reserves no memory | **Not met in two places.** `BrowserExports.WorldEditState()` created an array on each call, twice per frame (movement and camera traces); `GraphicsGameScene.AvatarPositions()` created one per frame for the lantern rule |
| `camera-systems` | Smoothing by `1 - exp(-rate * dt)`, pitch clamped, hard repositioning after a teleport, update after the target moves | Met: `PlayerCamera` (`FollowRate`, `MaxDescentLag`, `ResetFollow`); the scene advances the camera after the movement |
| `input-systems` | Radial deadzone with rescale, press edges, device in use, keys bound by position | Met: `PlayerMovement.Stick` (deadzone 0.18, rescaled), `PlayerGamepadButtons`, the `inputMode` event, and `KeyboardEvent.code` keeps WASD in the key position. **Not met:** no rebinding of keys exists; the bindings are fixed. A feature to decide with the maintainer, not changed |
| `save-systems` | Write to a temporary file and move into place; read defensively | Met on the server (`JournalWorldStore`, `CharacterProfiles`, `MissionStore`); the client's preferences are single values that already fall back when storage is refused. **Not met in one place:** `ai-cpu.js` read its preferences without a guard |
| `game-ai` | Separate deciding from moving; hysteresis on thresholds; recover an agent that is stuck; a per-tick budget | Met: `PlayerCompanionMotion`, `PlayerRemoteAvatars` (`NearEnter` 28 / `NearExit` 32, recovery after 0.30 s), `NpcScheduler` |
| `dialogue-systems` | Stable ids for topics, apart from the text | Met for what exists (`DialogTopics`); the conversations are authored lines plus the Guardian's replies, with no conditions or variables to add yet |
| `rpg` | Base stats plus a modifier stack, removed by source | Not applicable yet: `Rules/Character` follows the D&D 2024 SRD and has no equipment or effects. The rule applies when they arrive |
| `ai-behavior-trees-utility-ai`, `game-ui-ux`, `game-docs` | Behavior trees and utility scoring; interface rules; documentation | No behavior tree or utility score exists to check. The interface rules were applied on 2026-11-26. For the documentation, a script run outside the repository found 901 relative links in 334 Markdown files, none broken, and 56 anchored links, none unresolved; the skill's own checker expects a GDD layout this repository does not use |

Two smaller findings, not changed: 97 of the 285 activity records do not carry the three headings
the repository asks for, and the jump height already follows the exact kinematics of the launch.

## Changes

- **Jump press buffer.** A press made in the air is kept for `PlayerPosture.JumpBufferTime`
  (0.12 s) of the posture's own time. If the feet touch the ground inside the window the press
  becomes the next jump's request and the standing jump's rules apply to it: standing target,
  headroom, not crouched. After the window it expires. Clearing the controls drops it.
- **No memory reserved by the frame step.** `BrowserExports.WorldHasTunnels()` gives the tunnel flag
  to the movement and camera traces; `AvatarPositions()` reuses one array and resizes it only when a
  player joins or leaves; `PlayerAuthoredLayers.SampleGetUp` loops over its two axes instead of
  creating an array on each frame of the get-up.
- **Local AI engine and the browser storage.** `ai-cpu.js` reads, writes and removes its two
  preferences through guarded helpers, so a storage refused on every call (private modes, embedded
  frames) no longer stops a model load or a model switch.
- **Checks.** `RulesSmoke` gains `PlayerJumpBufferChecks` (5 checks) and `EngineFrameBudgetChecks`,
  which counts the bytes the engine's frame step reserves in ten simulated seconds, with a jump
  every three seconds, and fails on any. The JavaScript suite gains `ai-cpu-storage.test.mjs`
  (2 tests).
- Decision in [the jump buffer and frame budget](../../decisions/jump-buffer-and-frame-budget.md);
  the [player guide](../USAGE-JOGO.md) and the [movement plan](../PLAN-PLAYER-MOVEMENT-FOLLOWUP.md)
  mention the buffer.

## Validation and delivery

- `RulesSmoke`: 660 checks pass, none fails (12:08, 12:16, 12:28 and 12:33 UTC; the last on the delivered
  tree, the counted step reporting 0 bytes). The project compiles the engine's rules, not the scene's files.
- Negative controls (12:14 UTC), on a copy of the tree that is not the delivered one: with the
  buffer taken out of `PlayerPosture` and one array created inside the counted step, exactly the two
  new checks failed ("A press shortly before landing jumps on touchdown, once" and "Ten seconds of
  the engine's frame step reserve no memory"); the other 658 passed.
- The storage test against the published `ai-cpu.js` (`effe823`) fails with the refused storage;
  with the change it passes, and the JavaScript suite is 46 of 46.
- The engine's 285 sources were compiled with the C# compiler alone: 11 errors, all in the 5 files
  that depend on the source generators (`PlayerActionJson`, `PlayerAnatomy.AnatomyJsonContext`,
  `PlayerBodyJson`, `WorldPeerMessages`, `EnvironmentJson`), none of them changed.
- Not run here: a local `dotnet publish` of the client and the browser scenarios. The container's
  memory guard killed the builds of 2026-12-21; the published build is the Pages workflow's, which
  runs both suites and the build before deploying.
- Not verified: the feel of the buffered jump and the frame time on a real GPU. This container has
  none, and the count says nothing about GPU time. The maintainer judges both.

Delivery: published to `main` on 2026-12-21 in America/Sao_Paulo, at 09:36, as commit `dadc0cf` on top of
`effe823`. The Pages workflow (run 50802364264) ran the C# unit checks, the JavaScript suite, the build and
its four release checks (the mirrored impacts on the main thread and in the worker, the Guardian's tool
acceptance and the default renderer with its exits), and deployed at 09:52.

Check of the published build, about 09:55 on the same day, from this machine without a browser, against
<https://sufficit.github.io/sufficit-game-ultima/>:

- `build.json` names `dadc0cf`, and the `ultima-renderer` meta tag reads `graphics`.
- Every file the page and its loader declare (4 in the page's integrity table, 65 in the loader's resource
  table) answers HTTP 200 with its declared SHA-256.
- Not run: a browser scenario on the production site. The maintainer plays the buffered jump and judges
  the feel.
