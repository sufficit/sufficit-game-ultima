# Migration from Python to .NET

## Investigation

Python remained in 15 tracked files. They covered the superseded HTTP
server, two example agents, CPU-model benchmark orchestration and
offline character-asset scripts. The browser client and deployed API
already used Blazor WebAssembly and ASP.NET Core.

## Changes

- Retired the fallback Python server and its separate content snapshot.
  ASP.NET Core continues to provide the existing API.
- Added [Ultima.Tools](../../tools/Ultima.Tools/) with an HTTP agent, a
  headless voice agent, static asset serving, CPU-model qualification,
  GLB inspection and garment motion baking. The voice CLI forwards HTTP
  signaling in .NET and uses Chromium for WebRTC and Web Audio. It
  shares the game's browser negotiation and presence code.
- The benchmark verifies the existing artifact digests, serves runtime
  and weight files on loopback, isolates each garden API and writes a
  machine-readable result with browser and server logs.
- The fitted GLBs and editable Blender reference are the authoring
  sources. Initial topology and decimation for new shapes are editor
  steps. Prior procedural and cloth experiments remain in Git history.
- RulesSmoke checks for Python source files. The Pages workflow builds
  the new CLI and validates the rig and regenerated garment files.

## Validation and delivery

- Release publish, 296 RulesSmoke checks, 16 Node tests and seven API
  integration scenarios passed.
- Both fitted GLBs reproduced their topology, rig and every binary
  accessor exactly, including garment morphs. Repeating the new bake
  was byte-identical. The release keeps the original checked-in files.
- Chromium passed the outfit and posture scenarios locally in main
  and worker modes. The API agent joined, moved, spoke, queued three
  orders and observed job events. Two voice agents exchanged named
  chat and RTP audio and left an empty room.
- An isolated CPU driver verified process orchestration, loopback
  hosts, ranged weight downloads and the result schema in the qualified
  and rejected paths. The real LFM2.5-350M trial loaded the model and
  reported `rejected` with 0/6 matching cases and 2 timeouts.
  This migration did not change the model or its instructions.
- [GitHub Pages](https://github.com/sufficit/sufficit-game-ultima/actions/runs/46272433624)
  deployed build `a3df01e1975b341dd79b13fcbd7070f9e4f74121`. Both live
  renderer modes passed the outfit previews.
