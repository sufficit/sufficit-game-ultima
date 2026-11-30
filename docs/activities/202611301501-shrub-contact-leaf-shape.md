# Preserve leaf shape during shrub contact

## Investigation

The screenshot showed leaf triangles visibly warped near the legs. The
contact shader evaluated pressure, radial direction and branch crush for
each vertex independently, which changed a card's shape and visibly stretched
the detailed atlas while the player occupied the foliage. A local close-up
with the player stopped inside the shrub reproduced the distortion.

## Changes

- Use the pinned atlas UVs and triangle connectivity to identify leaf
  cards. Each card receives the same anchor at its stem-facing edge.
- Apply one common contact translation to all vertices in a card. Stems
  retain per-vertex flex. Soften the push direction near the body center
  and enable more horizontal separation at shin height.
- Keep contact pressure, branch variation, recovery and separate wind
  motion on the shared mesh. Leave the detailed material on the shrub.

## Validation and delivery

- Release publish, RulesSmoke and 43 Node checks passed.
- Local Chrome WebGL2 main/worker and WebGPU main compiled the shader and
  checked equal anchors on 706 leaf triangles. Pressure rose during the
  crossing and returned to zero with fixed plant transforms.
- Before/after WebGL2 close-ups with the player inside the foliage showed
  the new cards retain their outline and vein pattern under contact.
- [Pages run 46479116563](https://github.com/sufficit/sufficit-game-ultima/actions/runs/46479116563)
  deployed `b20dfa83bbfe9ec890e729864253859864da7aba`. The live WebGL2
  worker verified the shared anchors, body contact and recovery to zero.
