# Rock roofs over closed excavations in the Graphics scene

## Changes

- An excavation that lies below all the ground around it gains the 0.5 m rock
  slab the Babylon.js game draws, decided by the engine's `CanCoverCarve`.
- The slab stops the camera, lets clicks through and hides once its resource
  id is in the collected list.
- The C# scene reads the excavations from the journal without a JSON round trip.
- The streaming scenario checks that only a closed excavation gains a roof and
  that the roof leaves with it.

## Pending

- Hiding a collected roof and the camera stopping at one have no scenario.
- Not seen on a real GPU, and the cost per frame is not measured.
