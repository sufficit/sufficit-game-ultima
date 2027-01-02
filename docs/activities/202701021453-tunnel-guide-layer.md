# The engine keeps the tunnel line drawn

Step 1 of [three views](../PLAN-VIEW-LEVELS.md): the 3D scene no longer keeps the pieces of the tunnel line.

- `WorldTunnelGuideLayer` keeps each piece and says which to draw and remove. A new point no longer redraws the whole line.
- The scene only draws and removes the pieces.
- No change in looks is intended. 4 new checks.

Not compiled or seen in a browser when this record was written.
