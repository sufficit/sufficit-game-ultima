# Dirt path material and footsteps

Use a detailed dirt and gravel surface, transient shoe prints, and dry dust
driven by local wind. Keep planted and painted terrain masks.

Acceptance requires a seamless detail texture on the garden path, boot tracks
and wind-driven dust on dry dirt, no dust during heavy rain, and the published
game running the new assets.

1. Complete — Compare licensed source materials and inspect foot contacts.
   [Stony Dirt Path](https://polyhaven.com/a/stony_dirt_path) supplies compacted
   soil and embedded pebbles. [Gravel Ground 01](https://polyhaven.com/a/gravel_ground_01)
   covers the surface in loose gravel and was less suitable for the path.
2. Complete — Integrate the path surface, prints and dust. The local Release
   publish passed Chromium smoke tests on both the main thread and worker
   with WebGL. Walking 2.2–2.4 m produced six or seven nearby prints and
   visible dust. The return walk in heavy rain produced prints and no new
   dust. RulesSmoke and the JavaScript suite passed.
3. In progress — Publish and verify the live garden.

Next action: push to main, follow the Pages checks and repeat the browser
smoke test on production.
