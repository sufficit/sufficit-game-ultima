# First garden mission

## Investigation

- The content API lists the quest "Primeiros passos" and the server has a mission
  board, but no game client code used either.
- The mission board accepts events only with an agent key, which a public
  browser client cannot hold. It serves the office environment.
- Collected resources already live in the browser's IndexedDB bag. Placements
  are confirmed by the shared game server.

## Changes

- `GardenMission` (`src/Missions/`) holds the rules: accept the Guardian's
  request, gather 3 objects, plant flowers, return for the reward.
- Gathering advances only when the bag stores a new object. Planting advances
  only when the server confirms this player's flower placement.
- `GuardianTopicsChanged` supplies the Guardian's topics for each step, so the
  mission needs no language model.
- `MissionCard` shows the objective and the tool for the current step.
- The reward has a stable id, so the bag stores it once. A completed mission
  grants it again on load if the first save was lost.
- Progress is saved in `localStorage` (`ultima.missao.v1`). It is local to the
  browser and a player can edit it, so it must not grant anything of shared value.
- A short click is now measured by the input events' own time. It was measured when
  the page handled them, so a slow frame could turn a quick click into a long one.
- The server was not changed.

## Validation and delivery

- The C# unit checks (696) and the JavaScript tests (50) passed locally.
- The development container ran out of memory while playing the mission in a
  browser. The `garden-mission` release check now plays it against an isolated
  world before every deployment. A manual workflow run on another branch runs
  the same checks without deploying.
- The browser check uses the Babylon.js scene and adds gathered objects through
  the bag's bridge. The default WebGPU scene needs a check on a real GPU.

### Delivery

- Published to `main` as `6b6c7d1` (three commits on top of `778ac87`) on
  2026-12-23. Pages run 51331569102 passed every job, including the
  `garden-mission` release check, and deployed the site.
- The live site was checked after the deployment: `build.json` reports
  `6b6c7d1`, the default renderer is `graphics`, and the 4 page files and 65
  loader files are served with their declared SHA-256.
- Not checked: the mission played on the live site, and the mission in the
  default WebGPU scene.
