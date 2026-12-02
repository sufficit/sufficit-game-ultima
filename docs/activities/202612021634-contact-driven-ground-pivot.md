# Contact-driven ground pivot

## Investigation

The original solver tested both rotation signs in a fixed order around the moving grip. The release log, two measured palm anchors and the existing material and slope response provided a controlled way to compare the left end, right end and middle with the same load.

## Changes

The C# solver locates the first blocked translation, intersects the oriented footprint with the obstacle boundaries, and chooses the support along the line of the applied palm force. The moment around that support determines the signed rotation. A contact span supporting the push line has zero moment. The swept turn checks the load and the player's new path before committing their coupled motion. The debug overlay adds a red impact marker and a curved arrow for the turn.

The `contact-pivot` Chromium scenario stages the shipped log and inserts a controlled obstacle on an isolated page. It uses normal grip and movement inputs, checks contact and signed yaw for each tip, a pinned player and load at a centred wall, both palms through reversal, and collision restoration. Its JSON includes p95 time inside the movement call and p95 time between actual rendered frames. Timing is reported per environment. Geometry uses horizontal collision footprints and a single effective support, not per-triangle contact or a general rigid-body simulation.

## Validation and delivery

Run `bash scripts/test-contact-pivot.sh` to regenerate catalogs, publish locally and replay all six cases. The Pages workflow runs this against its own compiled artifact before deployment. Local RulesSmoke, 36 Node tests, Release publish, and both browser modes passed. Locally the 52.8 kg log turned approximately -19.4 and +19.6 degrees and held zero yaw against the centred wall. The 60 FPS budget was exceeded for full-frame p95 under headless rendering, including with software rendering; reference integrated-GPU performance remains unverified.

[Implementation](https://github.com/sufficit/sufficit-game-ultima/commit/94a25b8a189ad4c243de1a5f983931a64743734e) · [Pages workflow](https://github.com/sufficit/sufficit-game-ultima/actions/runs/46950186926)

Pages completed successfully and public build 94a25b8a189ad4c243de1a5f983931a64743734e passed all six replays. Public movement p95 was 0.2–0.3 ms. Draw intervals at p95 were 16.8–16.9 ms on main and 21.0–28.3 ms on worker. The left, centre and right turns were approximately -19.4°, 0° and +19.6°. Max palm error across the six cases was below 0.001 cm.
