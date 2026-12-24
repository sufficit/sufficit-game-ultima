# Blender compatibility

Objective: let an artist keep a model in Blender and bring it into the game with
one repeatable command, without hand-made export settings. Requested by the
maintainer on 2026-12-24 as research and documentation. The stages below are
not implemented; the section "Where it stands" lists what already exists.

## Decision proposed

- The `.blend` file is the editable source. GLB (glTF 2.0) is the only format the
  game and the server read.
- Blender itself performs the conversion, from the command line. Godot does the
  same: it [calls Blender to produce glTF][godot-formats].
- Game data travels as Blender custom properties, exported to glTF `extras`.
- No `.blend` parser in C# or in the browser. It is Blender's internal format,
  and modifiers, nodes and drivers need Blender to be evaluated.

## Where it stands (read from the code on 2026-12-24)

| Part | Today | Gap |
| --- | --- | --- |
| `Sufficit.Graphics.Formats.Gltf` | Reads and writes GLB: skins, animation, instancing, Draco, meshopt | Node `extras` are kept as strings, so numbers and booleans are written back as text |
| `Sufficit.Graphics.Formats.Blender` | `BlenderConverter` runs `convert.py` in a local Blender, for `.fbx` and `.usd*` | Rejects `.blend`; does not enable `export_extras` |
| Library CI | Runs without Blender | The real conversion is not exercised |
| Game | Uses `GltfReader` for the cast, placements and the workshop | Does not define a property contract |
| `app/WorldAssets.cs` | Accepts GLB up to 2 MB and 30,000 triangles | The artist learns about the limit only on upload |
| `assets/characters` | `humanoid-reference.blend` (4.5.3 LTS) and its GLB | The GLB is exported by hand |

## Conversion contract

### Command

```bash
blender --background --factory-startup --disable-autoexec \
  --python-exit-code 3 --python convert.py -- model.blend model.glb
```

For `.blend`, `convert.py` opens the file with
`bpy.ops.wm.open_mainfile(filepath=source, load_ui=False, use_scripts=False)`
instead of importing into an empty scene. The other extensions keep their path.

### Export options

| Option | Value | Reason |
| --- | --- | --- |
| `export_format` | `GLB` | One file |
| `export_yup` | `True` | glTF is Y-up |
| `export_extras` | `True` | Off by default; carries the game data |
| `export_animation_mode` | `ACTIONS` | One clip per action; `SCENE` stays for USD caches |
| `export_influence_nb` | `4` | A glTF reader may support [only four][gltf-spec] |
| `export_def_bones` | `True` for rigs with control bones | Leaves control bones out |
| `export_apply` | `True` only without shape keys | Applying modifiers [drops shape keys][exporter] |

Lights and cameras stay off, which is the exporter's default. Names and defaults
were read from the exporter's `main` branch (5.4.25). Each one must be checked
against the pinned Blender version; an unknown option makes the operator fail.

### Axes and units

- One Blender unit is one metre. Apply rotation and scale before rigging.
- Ultima `(x, y, z)` is Blender `(x, -z, y)`. The exporter converts back, so no
  code of ours may rotate the model again.
- A model facing -Y in Blender faces +Z in glTF.
- glTF does not guarantee unique names. Bones resolve by index at run time, and
  the validation step rejects duplicate or missing joint names.

### Custom properties

The names below are a proposal. They use a prefix so other tools' properties are
ignored.

| Property | Type | Meaning |
| --- | --- | --- |
| `ultima_id` | text | Stable catalogue id |
| `ultima_category` | text | Catalogue category |
| `ultima_collider` | text | `none`, `box`, `sphere`, `capsule` or `mesh` |
| `ultima_light_rgb` | text | `#RRGGBB` |
| `ultima_light_lumens` | number | Luminous flux |
| `ultima_socket` | text | Attachment point, on an empty |

Unknown `ultima_*` names and wrong types are errors, so a typing mistake does not
silently remove a collider.

## What does not survive the export

- Procedural nodes outside the patterns the exporter recognises: bake them to
  textures. See the [exporter manual][manual].
- Curves and other non-mesh objects: convert them to meshes.
- Physics simulations: bake them to an action.
- In the `ACTIONS` mode, actions that are neither active nor stored in the NLA.

## Safety

A `.blend` file can carry Python. Conversion always disables automatic scripts,
but that is not a sandbox: Blender also parses complex binary data. Therefore:

- Convert only files from the repository or from the maintainer's machine.
- The game server keeps accepting GLB only. Accepting `.blend` from players would
  need an isolated worker with time, memory and network limits, and is out of scope.

## Stages

1. **Library: accept `.blend`.** Extend `convert.py` and `BlenderConverter`, add
   the options above and report Blender's version. Accept when a cube, a rigged
   mesh with two actions and a mesh with shape keys convert and reload.
2. **Library: typed `extras`.** Preserve JSON types in reader and writer, keeping
   the current string access for existing callers. Accept when text, number,
   boolean and array survive a round trip.
3. **Game: import command.** Add `import-blend` to `tools/Ultima.Tools`: convert,
   validate the properties, names, 2 MB and 30,000 triangle limits, and print a
   readable report. Accept when `humanoid-reference.blend` yields the same joints,
   triangle count and pivots (within 0.05 mm) as the checked-in GLB.
4. **CI: real conversion.** A separate job with a pinned Blender LTS and verified
   checksum, run only when the converter or a `.blend` changes. Accept when it
   passes on a runner without a GPU; the research found no primary source that
   guarantees this.
5. **Game: use the properties.** Colliders, lights and sockets read from `extras`.
   Accept when one lantern authored in Blender lights and collides as declared.
6. **Optional: Blender add-on.** A panel with the `ultima_*` fields and a preview
   button. [Skein][skein] is the reference: it edits a game's components in Blender
   and stores them in glTF. Start only if editing properties by hand proves slow.

Stages 1 and 2 are independent. Stage 3 needs 1; stage 5 needs 2 and 3.

## Risks and open points

- **Version.** The reference file was made in 4.5 LTS; 5.2 is the newer LTS. A file
  saved by a newer Blender may not open correctly in an older one. Pin one version
  for the repository; suggested: 5.2 LTS, after stage 3 passes with it.
- **Reproducibility.** Compare geometry, joints and clips, not GLB bytes: the
  exporter's output may change between versions.
- **`bpy` from PyPI.** Not recommended here: it is about 428 MB, needs an exact
  Python version, and offers nothing the command line lacks for this use.
- **C# models.** `IModel` and `ModelDescriptor` remain a separate path. Exporting
  them to GLB for editing in Blender is possible with `GltfWriter`, but the edited
  result would not return to C# code.

## Sources and limits of this research

Release dates and support windows came from search excerpts, not full pages. No
command in this document was run: this environment has no Blender.

- [Exporter manual][manual] and [exporter options][exporter]
- [glTF 2.0 specification][gltf-spec]
- [Blender command line][cli]
- [Blender 5.2 LTS notes](https://developer.blender.org/docs/release_notes/5.2/)
- [Godot formats][godot-formats] and [Godot collider suffixes](https://raw.githubusercontent.com/godotengine/godot-docs/master/tutorials/assets_pipeline/importing_3d_scenes/node_type_customization.rst)
- [Bevy example that reads extras](https://raw.githubusercontent.com/bevyengine/bevy/main/examples/gltf/load_gltf_extras.rs)

[manual]: https://raw.githubusercontent.com/KhronosGroup/glTF-Blender-IO/main/docs/blender_docs/scene_gltf2.rst
[exporter]: https://raw.githubusercontent.com/KhronosGroup/glTF-Blender-IO/main/addons/io_scene_gltf2/__init__.py
[gltf-spec]: https://raw.githubusercontent.com/KhronosGroup/glTF/main/specification/2.0/Specification.adoc
[cli]: https://projects.blender.org/blender/blender-manual/raw/branch/main/manual/advanced/command_line/arguments.rst
[godot-formats]: https://raw.githubusercontent.com/godotengine/godot-docs/master/tutorials/assets_pipeline/importing_3d_scenes/available_formats.rst
[skein]: https://raw.githubusercontent.com/rust-adventure/skein/main/README.md
