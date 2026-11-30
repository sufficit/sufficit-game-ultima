# Lantern render response

## Investigation

The map delta already bypassed terrain replay. Babylon still changed
light registration as the lantern switched. The Chromium probe recorded
three enable/disable calls for three switches in a fixed scene.

## Changes

The renderer retains point light and receiver bindings across manual or
sensor transitions. It drives light intensity to zero while the fixture
is dark. Both globe variants retain their bindings across visibility changes.
Overlapping receivers keep their closest lights within the existing per-mesh
budget, including lights that are temporarily dark. Geometry and streaming
changes may still update the receiver list.

## Validation and delivery

- Release WebAssembly publish, RulesSmoke and 32 JavaScript tests passed.
  The renderer tests verify the same receiver arrays through switching,
  the sensor and a crowded receiver.
- Published build `25c594a74493a2e703e0b2f5446ec50394f73f0b` passed the Chromium keyboard, remote switch
  and missing-event recovery tests with the worker and the main thread.
- A Chromium probe using actual Babylon meshes and a stationary fixture
  measured zero registration changes and zero receiver reassignments
  during three switches. The measured output was 0, 1.05 and 0.
  Full-scene software frame intervals varied between runs, including
  without switching, and were not used as a no-stall guarantee.
