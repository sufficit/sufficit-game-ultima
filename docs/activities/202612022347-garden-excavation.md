# Garden excavation

## Investigation

The garden palette used one grey rock treatment for carved slopes. Top-down surface texture coordinates stretched on steep walls. The edit journal already reconstructs the original terrain and the backpack hides previously collected resource IDs.

## Changes

Surface depth is measured against the unedited height at the same world coordinates. A cut blends through topsoil, clay and rock. The Babylon material uses elevation when sampling cut-wall detail. The C# palette supplies both renderers.

A repeatable world-cell hash distributes pebbles below 0.22 m, iron ore below 1.25 m and copper ore below 2.4 m. These are minimum exposure depths, not guaranteed drops. Cell and stratum identify each deposit. In Babylon the backpack collection path handles them like other gatherable objects; instances of each mineral share geometry. The experimental Graphics scene batches their geometry by material.

An aquifer at world Y = -3.5 m creates level, translucent water where excavated ground intersects it. The terrain clips the sheet at the shoreline. This is an exposed water table for surface edits, without fluid flow or tunnel flooding. Chunk rebuild and eviction manage the geometry.

## Validation and delivery

RulesSmoke covers shallow and deep excavations, deterministic regeneration, undo and the unedited palette fingerprint. The JavaScript suite passed all 43 tests. The Release client and terrain WASM published locally. Chromium with SwiftShader exercised a 7 m radius cut down to Y = -4.5 m. Babylon showed stones, both ores and groundwater in the main and worker paths, then removed them on undo. A collection update hid the selected copper ore. This replay used an isolated untrimmed client after an incremental trimmed client hit a Mono interpreter assertion at startup. The Graphics adapter compiled; its appearance and integrated-GPU frame times were not measured.
