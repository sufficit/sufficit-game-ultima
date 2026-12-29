# Modelling props with Sculta

[Sculta](https://github.com/wrong-nebula/sculta) (MIT) lets an AI agent build 3D
props from short text scripts, through a local MCP server. It needs Node.js 18 or
newer, and neither Blender nor a GPU. It is a development tool: the game does not
ship it.

## Connect

`.mcp.json` at the repository root declares the server for Claude Code and other
clients that read this file. Open the client at the repository root, because the
server's file access is limited to the relative `assets` folder. The version is
pinned; change it on purpose.

In Genius, add a stdio MCP server with the same command and arguments, using the
absolute path of `assets` after `--root`.

## Files

| Path | Content |
| --- | --- |
| `assets/sculta/<id>.sculta` | Editable source |
| `assets/glb/<id>.glb` | Exported model, packaged by `scripts/build-assets.sh` |

Keep preview images out of `assets/glb`.

## Rules for a model

- Work in metres, Z up, with the base at `z = 0`. The GLB export converts to Y up.
- Use `strict=true`, and `scene=true` when the model has more than one part.
- Stay within 2 MB and 30,000 triangles, the upload limits in `app/WorldAssets.cs`.
- Record the origin of each packaged model in `assets/LICENSE.md`.

## Export from the command line

```bash
npx -y sculta-3d@0.6.0 eval --strict --scene --out assets/glb/prop.barrel.glb assets/sculta/prop.barrel.sculta
```

A packaged model appears in the `/graphics` preview. Making it placeable in the
world also needs its id in the server and content catalogues.

## Models built by the Guardian while the game runs

Set `ULTIMA_SCULTA_MCP` on the game server to the path of `sculta-mcp.mjs`
(package `sculta-3d@0.6.0`); `node` must be on the server's `PATH`. Without the
variable the Guardian does not offer these tools.

- `create_model` builds a model from up to 16 simple parts and places it near the player.
- `reshape_model` changes one overall dimension, or replaces the parts, of a model
  built that way. The id stays and the SHA-256 changes, so open games replace it.

Both go through `POST /v1/game/garden/tools` after the player confirms. The server
generates the Sculta script from validated numbers; it never runs text from the
player or the language model. The catalog entry keeps the editable `recipe`.
Replacement in place works in Sufficit.Graphics. The Babylon.js fallback keeps the
first shape until the page reloads.

Checks: `guardian-models` in `tests/ServerIntegration` and `guardian-live-models` in
`tests/WorldCollisionE2E`. The browser scenario uses fixed language model answers.

Characters, rigs and animation stay on the path described in
[Blender compatibility](PLAN-BLENDER.md).
