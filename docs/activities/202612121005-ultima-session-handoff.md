# Graphics migration: 12 December checkpoint

## Investigation

Ultima started at `22065a9`. The client pins Graphics 1.0.132 (`4965bbc` in
[sufficit-graphics](https://github.com/sufficit/sufficit-graphics)). Its main at `39d35fa` adds documentation only.
No dependency change is needed. Fetch both repositories again before resuming parallel work.

## Changes

`GraphicsIris.Tint` ports the pixel loop from `character-appearance.js` to C#. It expects decoded RGBA bytes,
not an encoded JPEG. The game does not call it yet. Babylon remains the default; use `?renderer=graphics`
for comparisons. The [lawn comparison](202612041820-graphics-lawn-parity.md) already covers planted grass;
continue coverage and ground texture work rather than starting over.

## Validation

Release client: 0 errors, 126 warnings. Node: 44/44 passed. RulesSmoke passed.
Run `dotnet run --project tests/RulesSmoke -c Release`. The iris vector checks partial and full saturation,
clipping, alpha and unchanged dark and neutral pixels. This is not a browser rendering test.

## Next steps

1. Decode the original `avatar-eyes` once per source, tint a private copy with `Body.Eyes` on profile changes,
   bind it in `GraphicsCastSkin.StyleMesh` without touching the shared template, and compare two profiles
   in Worker and Main. Check gait, posture and dance numerically against Babylon.
2. Port lift, carry, placement and palm contact. Reconcile camera views, terrain seams/cache, browser services,
   shared environment, Guardian dialogue and intermittent world undo. See the [prior queue](202612041950-ultima-session-handoff.md).
3. Finish foliage, sky and crowd. Compare CPU/GPU and p95 on matching scenes before deciding on the default.
   Keep Babylon until regressions and published visual comparisons pass.
