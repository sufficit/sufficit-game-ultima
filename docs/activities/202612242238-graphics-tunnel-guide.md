# Tunnel guide in the Graphics scene

## Changes

- The tunnel tool shows the points chosen so far, as the Babylon.js game does:
  a short amber post for the first point, then a line between the points.
- The guide leaves when the tunnel is sent or the tool changes.
- `ultimaGraphicsStats` reports the guide's segments (`tunnelGuide`), and the
  `graphics-host` scenario checks that the guide appears and leaves.

## Pending

- The Pages workflow does not run `graphics-host`, so the new check has not run.
- The line between two points has no scenario.
- Not seen on a real GPU.
