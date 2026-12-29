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

Characters, rigs and animation stay on the path described in
[Blender compatibility](PLAN-BLENDER.md).
