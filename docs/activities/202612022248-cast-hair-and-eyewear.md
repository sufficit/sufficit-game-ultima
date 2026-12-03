# Cast hair and eyewear

## Investigation

The portrait could show glasses on the front of a shared head, but the frames had no depth or arms in profile.
The existing hair mesh already had skin weights, strand UVs and artist-authored normals. The rendered artwork
and the incoming face crop differed enough at the upper rim to require a range of row positions.

## Changes

The engine fits a rounded acetate frame to an animated head, with two rims, bridge and curved temples in one
mesh. A scene can equip it with `profile.eyewear = "glasses"`, including on characters with no profile image.
The automatic option looks for each lower rim, both outer edges and the bridge. The `"none"` option removes
the 3D mesh. Artwork printed in the original face texture is preserved. Front-facing portraits with a dark
sample above the forehead can also supply the color for a raised, swept variation of the original hair.
The model keeps its original skeletal binding, material textures and normals. Geometry is changed only on
the actor's own copy. Updates and removal release the accessory and restore the original hair.

## Validation and delivery

- Release publish, RulesSmoke and 43 JavaScript tests passed. The rim test covers partial frames, a missing
  bridge and a shifted upper edge.
- Chromium rendered the fit from the front and side, followed the seated pose, and removed the accessory
  in the worker. A separate standalone binary glTF round-tripped through Babylon with 1,053 vertices.
- A six-second Chrome comparison in the same fourteen-character scene measured a 16.7 ms median frame interval
  both with and without the seven equipped accessories. This applies to that machine and scene.
- The [Pages run](https://github.com/sufficit/sufficit-game-ultima/actions/runs/47012092900) published
  `85364e8`. The public renderer equipped both hair and eyewear with the real incoming portrait.
  A separate worker check removed the accessory without removing the character.
