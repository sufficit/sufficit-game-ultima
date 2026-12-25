# A jump press made just after walking off a ledge still jumps

Recorded on 2026-12-21 in America/Sao_Paulo, at `main` `435f10f`. It is the delivery record of
[the ledge jump decision](../../decisions/ledge-jump.md), which follows
[the jump press buffer](202612210825-gamedev-skills-engine-review.md), and belongs to
[the player movement follow-up](../PLAN-PLAYER-MOVEMENT-FOLLOWUP.md), checkpoint 4.

## Investigation

- The jump press buffer made a press made in the air wait for the touchdown, and left one case open
  as a play decision: the character walks off a ledge and presses jump a few frames too late. Before
  this change that press only waited for the landing, so a slip at the edge of a platform, a step or
  a piece of furniture could not be recovered. On 2026-12-21 the maintainer reviewed the proposal
  (a 0.10 s window) and chose to add it.
- Read in `PlayerPosture`: the window can count the posture's own time from the step in which the
  support leaves the feet, as the press buffer does, so it holds at any frame rate and through a
  pause. A grounded jump loads the legs for `TakeoffDelay` (0.10 s) before leaving: a ledge jump
  that waited would spend the whole window falling, so it leaves at once. Its approach could not
  come from `JumpApproach`, which probes the ground behind the player and would now sample the
  floor below the edge; the flight keeps the ground travel of the last grounded step.
- A press made after the window must stay what it was, an air press that waits for the touchdown,
  and a ledge jump is one jump: the window opens only when the support leaves the feet, and a
  launch closes it.

## Changes

- `engine/Ultima.Simulation/PlayerPosture.Jump.cs`: `CoyoteTime` (0.10 s) and `LedgeJumpOpen`.
  `LaunchJump` takes the height it leaves from, and a launch closes the window.
- `engine/Ultima.Simulation/PlayerPosture.cs`: the window counts down in flight and opens when the
  support leaves the feet other than by a jump. Inside it, a press by a standing character is a
  request like one made on the ground: it launches at once from the falling feet, without the leg
  load, under the standing jump's other rules (headroom above the feet, controls not taken). A
  press after the window is buffered for the touchdown as before. Legs still loading when the
  edge comes take off from the edge with the charge they had gathered.
- `engine/Ultima.Simulation/PlayerMovement.Airborne.cs` and `BrowserExports.PlayerPosture.cs`:
  `PlayerMovement.LedgeJumpApproach`, the last grounded step's travel on level ground.
- `tests/RulesSmoke/PlayerLedgeJumpChecks.cs`, nine checks: the window's length, the launch from
  the falling feet, the press one frame too late, whole frames from 30 to 144 FPS, the edge's own
  frame, the single launch, the press buffered after a jump, the standing jump's rules and the
  approach.
- `decisions/ledge-jump.md`, and the buffer decision's open case now points to it;
  `docs/USAGE-JOGO.md`, `docs/PLAN-PLAYER-MOVEMENT-FOLLOWUP.md`, `docs/README.md` and the project
  skill `.agents/skills/ultima-player-motion/SKILL.md`.

## Validation and delivery

- The rules could not be compiled in this container. Eight builds were attempted in two rounds on
  2026-12-21 (22:27 and 22:44 UTC); the memory guard stopped each one (exit 137) before a single
  check ran, with about 1.2 GB of the 2 GB taken by the executor's own service.
- The change was then validated by the repository's workflow on the validation branch
  `game/coyote-time` and its pull request (#1), which runs the checks and deploys nothing:
  run 50932789530 (00:13 to 00:14 UTC on 2026-12-22). `RulesSmoke` reports 669 checks and none
  fails (`TODOS OS TESTES PASSARAM`), the nine ledge checks among them; the repository tools build
  and validate; the JavaScript suite is 46 of 46. The two compiler warnings are in older files
  (`PlayerMovement.cs` CS9124 and `PlayerJumpBufferChecks.cs` CA2014), none in this change.
- Not run: a local `dotnet publish` of the client and the browser scenarios (`step`, `collision`,
  `input-devices`). The ledge was not walked off in a browser.
- Not verified: the feel on a real device. The checks run the rules without rendering; the
  maintainer judges the feel in the published game.
- Published on `main` on 2026-12-22 (00:25 UTC) with the pull request closed as merged. The Pages
  run 50934807917 (00:25 to 00:40 UTC) passed its eight steps: the file-size check, the build, the
  four release checks (`contact-main`, `contact-worker`, `guardian`, `renderer-default`),
  `package-pages` and `deploy`.
- Checked on the published site at 00:44 UTC: `build.json` is `435f10f`, the page answers HTTP 200,
  and `ultima-live-verify.py` reports `VERIFIED` (the page's 4 files and the loader's 65 files served
  with their declared SHA-256). The ledge was not walked off in the published game.
