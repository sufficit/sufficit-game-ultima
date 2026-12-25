# Object mass and carrying effort

## Investigation

The original rocks in the default garden span at least 87 cm in width. With stone
density they are far heavier than a hand-carried object. The fallen log model
includes branches and openings, so its bounds enclose substantial empty volume.

## Changes

- [Physical asset declarations](../../engine/Ultima.Simulation/WorldAssetPhysics.cs) combine
  density in kilograms per cubic metre and the occupied fraction of the scaled model
  bounds. Local dimensions measure mass consistently under rotation and support
  nonuniform scale. The shared gravity constant converts mass to weight in newtons.
- [Carry rules](../../engine/Ultima.Simulation/WorldCarry.cs) compare weight with the avatar's
  lifting capacity, based on body mass, arm proportions and current vigor. Increased
  effort lengthens the lift, changes the grip and brace, and limits movement pace and
  jump impulse. An object above capacity stays in place.
- The garden emits additional loose stones from the existing meshes, using a nominal
  span of 20 to 35 cm in both scenery profiles. The action notice reports the
  estimated kilograms and fraction of capacity.

## Validation and delivery

- RulesSmoke, 33 Node tests, terrain WASM, Release publish and the browser collision
  scenario passed. The jump test verified that reduced launch impulse stays ballistic.
- Local Chromium measured a 34.90 kg log at 73%, a 10.66 kg stone at 22%, and a 1.74 kg
  fern at 4%. The 70 kg avatar refused a 62.95 kg stump. Identical sprint input for
  42 simulation frames covered 2.08 m unloaded and 0.88 m with the log.
- A Web Worker test in the low-poly scenery profile lifted and set down a 9.69 kg stone.
- Implementation [312e41d](https://github.com/sufficit/sufficit-game-ultima/commit/312e41d).
  GitHub Pages reported build `312e41dc54b43eef664362636d10f9144f1f6c3c`. Production browser checks covered the log,
  fern and loose stone, including lifting, transport and placement in the main-thread
  and worker renderers of the [garden game](https://sufficit.github.io/sufficit-game-ultima/).
