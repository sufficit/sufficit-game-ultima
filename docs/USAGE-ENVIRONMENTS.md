# Environments and missions

Open **Painel → Ambientes → Escritório** in Ultima. The office opens in
third person at the reception, with the garden player avatar. Follow the central aisle to the workstations
and enter the glass meeting room through the open doorway.

- On desktop, focus the scene and use WASD to walk.
  Use the arrow keys or drag the mouse to look and hold Shift to move faster.
- On touchscreens, use the left stick to walk and the right stick to look.
- With the scene focused, the controller's left stick moves and its right
  stick turns the camera.

Press **V**, click the mouse wheel, press the controller's right stick
(**R3**), or select **Alternar câmera**. Each input cycles from rear
third person to first person to close third person. The close view follows
behind the character and aims with mouse movement. Scroll to adjust between
1.85 m and 3.80 m in clear space. Walls can reduce the distance.
**Esc** releases the pointer. [Camera controls](USAGE-JOGO.md#camera-views)

Use **Painel → Ambientes** to return to the environment picker.
The walkable office has no in-game mission controls.

Players using the same multiplayer invitation keep the same room when they
change environments. The office shows each player while they are in the
office. A friend who is still in the garden appears after opening the office.

## Author an environment

The built-in [catalog](../src/wwwroot/environments.json) contains the garden and
the office. Each record declares its ID, name, description, and either terrain
settings or an object scene. The latter specifies camera, background, geometry,
and optional stations. A scene may also declare walking bounds, a spawn point,
solid furniture, material finishes, signs, and lights. Add another record to make it selectable in **Ambientes**.
`defaultEnvironment` names the one the first page opens: terrain or a scene.
The optional `mechanics` object turns on `carry` (loose objects), `guide` (the
Guardian) and `companion` (the wanderer) for that environment. One left out of
the object is off. Without the object, terrain has all three and a scene has
none. Only the Sufficit.Graphics renderer reads it. In a terrain
environment, `terrain.guide` is where the guide stands and `terrain.wanderer` is
the centre of the companion's patrol. In an authored scene
the same places are `scene.guide` and `scene.wanderer` (`x`, `z`). They are
required when the matching switch is on, and need `scene.walk`: the guide, and
the companion's whole 1.4 m patrol, must fit inside its bounds. Keep them clear
of furniture, which is not checked.
`content.dialogue` gives them something to say in an authored scene: `guide` and
`companion`, each with `lines` (1 to 12), optional `topics` (up to 8, each with
`id`, `prompt` and `reply`) and an optional `name`. The player presses E near
one to talk. A character without dialogue offers no conversation; dialogue for a
terrain environment, or for a character that is off, is refused. No AI answers.
The optional `content` object changes rules, items and character models for that environment, in
the Sufficit.Graphics renderer only. `content.rules` accepts `talkRadius`,
`lanternReach`, `lanternReachHeight`, `mapRange` (metres), `tooFar` and
`alreadyCollected` (messages). `content.items` is a list by `id` with `name`,
`size`, `carryKind`, `density`, `fill`, `blocking` (`WhenPlanted`, `Always` or
`Never`) and `trunkRadius`. Anything left out keeps the garden's value; a new
`id` adds an item, but not its 3D model.
`content.models` accepts `player`, `guide` and `companion`: ids of character
models from the published model packages. Remote players wear the companion's
model. One model may serve several characters. A model with a `robe` group has
no legs or arms to animate, so use it for a guide that stands still.
Use `solid: true` on visible boxes for ordinary collision and low step
support. The optional `scene.colliders` array adds invisible
movement barriers with center `x, y, z` and `width, height, depth` in metres.
Use these to reserve space around multi-piece objects such as planters.
On descent, visible solid tops below the avatar can support a landing.
Clearing the ledge footprint lets the avatar fall to the next support.
Authored scenes and terrain presets open through the same engine. A scene
with walking bounds is playable. A scene without walking bounds opens as a
station preview. The garden API's shared terrain and NPCs belong to the
default terrain preset. [Engine architecture](../ARCHITECTURE.md#one-engine-and-a-continuous-world)

Players can design environment definitions as JSON. The pilot loads a published
catalog. The in-game editor and publishing permissions for player environments
are future work.

## Automatic world generation: terrain layers

**Generation rule for future worlds.** Each biome defines the materials eligible for each
layer, their relative weights, and a minimum and maximum thickness in metres. Use the world
seed and world coordinates to choose both the material and the thickness. Neighbouring
columns should share broad geological formations, with thickness varying smoothly across
chunk boundaries. Measure depth downwards from the original surface and stack the sampled
thicknesses so the layers meet.

For example, a garden profile could start with 0.15–0.45 m of topsoil, followed by
0.5–2 m of clay or sandy loam, then weathered rock. A 1 m cut could expose rock in one
part of the garden and clay in another. These ranges illustrate the rule for authors.
Stones and ore are inclusions within eligible layers. The water table has its own world
elevation, so the same layer can be dry on a hill and saturated farther downslope.

Digging reveals the existing column. Reopening a save, approaching from a neighbouring
chunk, or undoing and repeating a cut must reproduce the same boundaries, materials and
deposit identities. A collected deposit stays collected.

**Current garden.** The shipped profile blends topsoil, clay and rock using depth and
local noise. Pebbles, iron and copper have fixed minimum exposure depths, and groundwater
is level at world Y = −3.5 m. Weighted material choices and configurable thickness ranges
are a generator design requirement. [Garden excavation implementation](activities/202612022347-garden-excavation.md)

## Characters from outside data

A scene can receive its characters from outside the game: who is there, what each one is doing and which of
them have an open exchange. The scene declares where they go, in `scene.cast`:

```json
"cast": {
  "seats": [{"x": -6.8, "z": -3.52, "yaw": 3.141593}],
  "meetings": [{"a": {"x": 4.4, "z": 1.9, "yaw": 1.570796}, "b": {"x": 5.5, "z": 1.9, "yaw": -1.570796}}]
}
```

`yaw` is in radians and 0 faces +Z. Characters take the seats in roster order; those beyond the last seat
stand in a line past it. Up to 64 seats and 16 meeting places.

The page that owns the data hands the game a cast:

```js
game.setCast({
  characters: [{ id: "a1", name: "Ana", state: "working", task: { title: "Review the order" } }],
  exchanges: [{ from: "a1", to: "b2" }]
});
```

`state` is one of `working`, `waiting`, `queued`, `idle`, `paused`, `failed`, `away` and colours the dot
beside the task under the character's name. Send the whole cast again whenever it changes. Characters that
are no longer in it leave; up to 48 are drawn.

In Graphics the state also shows in the body once the character stands in its own place: `waiting` raises a
hand, `queued` folds the arms, `paused` puts the hands on the hips, `failed` slumps and `away` turns its back to
the desk. `working` sits and `idle` stands at rest. Characters at the reception, visiting or in a meeting keep the
resting pose. `game.castStatus()` reports the settled stance in `stance`. The Babylon.js scene shows only the dot.

In Graphics, `task.since`, an ISO 8601 text or Unix milliseconds, adds how long the task has been open (`12 min`, `3 h`, `2 d`).
The task stays over its desk, or over the reception for its host, when the character walks away; a
character without a task or a desk keeps the line under its name. `castStatus()` reports `age` and `atDesk`.

A character can carry a `profile`. Its `badge` is an inline JPEG on the nameplate. An optional
frontal PNG crop in `face` supplies hints for the hairstyle, glasses, jaw width, nose width and lip volume. Both data URLs are limited
to 64 KiB each. The face itself is rendered from the animated anatomical model. A packed sRGB
`skin` color (0xRRGGBB) tints the skin, nose and lips together. The nose and lips use the body's
original triangles, UVs and skeletal weights. Eyes, brows and lashes retain their authored meshes.

`profile.features` accepts independent signed numbers from -1 to 1. Zero uses the original mesh.
`noseProjection` moves the nose tip, `lipFullness` adjusts lip volume, `eyeDepth` moves the eyes
within their sockets, `browLift` raises the brows and `lashLength` extends the lashes. Omitted
controls use portrait measurements where available, then stable defaults derived from the cast ID.
`jawWidth` and `noseWidth` also accept signed values. The optional `faceStyle: "feminine"` adjusts
the defaults for the jaw, nose, brows, lashes and lips. Set `hairStyle` to `"short"` or `"bob"` to
override the haircut suggested by the portrait. The bob derives from the original CC0 hair mesh.
The renderer applies updated profiles to existing actors.

In Graphics, the office draws articulated roster members, the name and task plate,
the status dot and the inline JPEG badge (up to 512 pixels on either axis). Its
cast uses the same C# seat and exchange navigation as Babylon. Graphics verifies
the Innerscene GLB before binding it to each actor's office pose. It supports the
`skin` color, every `profile.features` control above, `faceStyle` and the same stable defaults.
A compatible PNG crop (up to 512 pixels on either axis) can estimate jaw width,
nose width, lip fullness, haircut, hair color and eyewear when the profile omits the related
controls. Graphics draws the short and bob haircuts with the GLB's skinned hair
mesh. It also supports all four `hairPattern` values and both `hairOil` and `hairDryness` controls.
Graphics shapes the skinned locks and changes the material's roughness and root-to-tip tones.
Exposed hair temporarily darkens and becomes glossier in rain. The acetate frame and convex lenses follow the anatomical head joint.
The procedural body is the fallback if the anatomical model fails to load.

Graphics draws 100,000 animated strands on the nearest cast member within 2.7 m of the
camera, with hysteresis out to 3.1 m. In this view the individual strands provide all
coverage. Beyond it Graphics uses the skinned haircut. Babylon draws 100,000 animated
strands per head for up to four nearby cast members.

In both renderers, roots are sampled on the actual scalp mesh and anchored to the head joint.
Set `profile.hairColor` to a packed sRGB integer such as `0x9e5130` in JavaScript or
its decimal value `10375472` in JSON. The explicit color takes precedence over the portrait. Set `profile.hairDiameter` in μm
to select a typical shaft diameter (35–115 μm). If absent, the cast ID determines a stable typical
diameter. The strand distribution is also seeded by the ID and clusters around that value, with
slightly finer strands near the hairline and absolute bounds of 25–125 μm in bind space. Lengths
vary independently by strand, cut and scalp region. Short regrowth
is mixed in with the longer shafts, and thinner or longer strands bend more. The diameter envelope
is informed by [scalp microscopy](https://doi.org/10.1111/jmi.13365) and the
[adult trichogram](https://www.sciencedirect.com/science/article/pii/S0022202X15469076).
To choose the curl pattern in either renderer, set `profile.hairPattern` to `"straight"`, `"wavy"`, `"curly"`, or
`"coily"`. The default is straight. Waves bend across the direction of growth. Curls and coils
also turn outward and shorten the vertical drop of the haircut. Nearby strands share a loose
curl phase while retaining individual lengths and diameters. Set `profile.hairOil` and
`profile.hairDryness` independently between 0 and 1 (both default to 0). Oil groups adjacent
strands and darkens the roots, with sharper reflections. Dryness spreads the tips and softens
the highlight. These visual
controls are informed by studies of [hair curvature](https://pubmed.ncbi.nlm.nih.gov/17919196/),
[sebum spreading](https://doi.org/10.1111/srt.12613) and [cuticle wear](https://doi.org/10.1111/bjd.13241).

For subpixel strand coverage, Graphics uses four multisample coverage samples per render pixel.
Babylon defaults to two render pixels per CSS pixel, with explicit resolution settings and the
economy profile taking precedence.
Farther away the renderer draws the existing low-cost groom. The tips bend with the
world wind and the actor's movement. Rain gradually darkens and weighs down exposed strands, with
slower drying after the weather clears. Overhead scene boxes shelter the actors beneath them.

Set `profile.eyewear` to `"glasses"` to equip the acetate frame or `"none"` to suppress it.
Otherwise the engine looks for two outlined lenses and a bridge in the crop. The transparent
convex lenses sit inside the rims and produce view-dependent highlights. The fit follows the
anatomical eyes; both temples pass above the ear before bending behind it.

Two characters with an exchange walk to a free meeting place and face each other. When none is free, or the
second one is already in a meeting, the first walks to the second's side. They walk at 1.25 m/s around the
scene's solid boxes and colliders, and return to their seats when the exchange is gone.
Both renderers draw a teal line between the characters while the exchange is active.
An optional `title` appears above the midpoint when the player is within 3 m of either
character. In Graphics the link also works with explicitly assigned `spot` positions.

A page that embeds the game in a frame sends the same object as a message, and the game answers
`{ type: "ultima.ready" }` to its parent when it loads:

```js
frame.contentWindow.postMessage({ type: "ultima.cast", cast }, "https://sufficit.github.io");
```

The game draws what it receives and sends nothing else back. Credentials and the source of the data stay in
the embedding page. `game.castStatus()` returns each character's position and caption.

## Player body

The top-level `playerBody` entry in [environments.json](../src/wwwroot/environments.json)
configures the local avatar for both the garden and office. Omitted fields
receive the current avatar's defaults. A saved
[Characters API profile](USAGE-API-CHARACTERS.md) takes precedence when the
server is reachable. This example changes height, mass, build and skin tone.

```json
{
  "playerBody": {
    "species": "homo-sapiens",
    "height": 1.9,
    "mass": 86,
    "build": 1.08,
    "legRatio": 0.46,
    "femurRatio": 0.54,
    "waistCircumference": 0.92,
    "thighScale": 1.2,
    "upperArmScale": 1.15,
    "skin": { "red": 0.47, "green": 0.29, "blue": 0.20 }
  }
}
```

| Field | Valid values | Default |
| --- | --- | --- |
| `species` | `homo-sapiens` | `homo-sapiens` |
| `height` | 1.45–2.10 m | 1.75 m |
| `mass` | 35–220 kg | 70 kg |
| `build` | 0.80–1.20 body-width multiplier | 1.00 |
| `legRatio` | 0.40–0.48 of total height | 0.44 |
| `femurRatio` | 0.42–0.58 of the hip-to-ankle length | 0.50 |
| `armLengthRatio` | 0.30–0.42 of total height, shoulder to wrist | 0.35 |
| `shoulderHeightRatio` | 0.77–0.84 of standing height, measured from the soles to the shoulder pivot | 0.80518 |
| `upperArmRatio` | 0.43–0.57 of the shoulder-to-wrist length | 0.17 / 0.35 |
| `waistCircumference` | 0.60–1.65 m around the widest abdominal cross-section | Existing torso contour |
| `chestScale` | 0.80–1.25 chest diameter multiplier | 1.00 |
| `thighScale`, `calfScale`, `upperArmScale`, `forearmScale` | 0.75–1.50 regional diameter multiplier | 1.00 |
| `faceWidth` | 0.85–1.15 head-width multiplier | 1.00 |
| `earScale` | 0–1.40 ear-size multiplier | 0 (legacy silhouette) |
| `skin`, `eyes`, `hair` | RGB object with `red`, `green`, `blue` channels from 0 to 1 | Current avatar palette |

The catalog rejects an invalid profile. The game resolves dimensions at
scene startup. `legRatio` sets the hip height and `femurRatio` changes the
knee position within that length. The remaining segment length belongs to
the tibia. The arm ratios place the elbow and wrist in the same way.

The shoulder pivot uses the MPFB2 base rig as a reference, with separate outer shoulder and axilla
targets for the rendered sleeve. The default surface targets are from one
1.75 m ANSUR II profile near the sample medians. Existing explicit pivot ratios
still apply. [Shoulder reference study](activities/202611270952-humanoid-shoulder-references.md)

The regional multipliers apply after `build`. An explicit waist circumference
sets the abdominal diameter in meters independently of those multipliers.
The movement solver uses both leg lengths to keep the ankle on its target.
Mass is stored independently of all measurements for future force and inertia
rules. Limb sizes and chest scale describe geometry. Clothing and accessories
use the existing model appearance. [Species and body design](../decisions/humanoid-species-and-body.md)

## Game API

The hosted office uses the
[Ultima API on Sufficit Run](https://w-5bee2eba74174628a92a487c6a938f9b.run.sufficit.com.br/health).
For agents, the office board is
`/v1/game/environments/office/missions`. An unauthenticated request returns
`401`. Hosted credentials are stored as separate `author` and `agent` entries
in the workspace Secret `ultima-mission-credentials`. Give each integration
only the role it needs.

Configure `ULTIMA_MISSIONS_AUTHOR_KEY` and `ULTIMA_MISSIONS_AGENT_KEY` on the
ASP.NET Core server with distinct random tokens of at least 32 characters.
Both roles can read missions and submit events. The author role can also
publish definitions. Use HTTPS for remote servers.

| Request | Role | Purpose |
| --- | --- | --- |
| `GET /v1/game/environments/{environment}/missions` | Author or agent | List missions, objectives, counts, and the last recorded event |
| `POST /v1/game/environments/{environment}/missions` | Author | Publish a player-designed mission definition |
| `POST /v1/game/environments/{environment}/missions/{id}/events` | Author or agent | Record work against a mission objective |

Use `Authorization: Bearer <key>` with each request and
`Content-Type: application/json` when posting. Here is a mission definition.

```json
{
  "id": "daily-review",
  "title": "Review the daily report",
  "station": "review",
  "objectives": [
    { "kind": "task.started", "target": "daily-report", "required": 1 },
    { "kind": "task.reviewed", "target": "daily-report", "required": 1 }
  ]
}
```

An agent reads the board, performs work in its own runtime, and reports the
relevant event. The supported event kinds are `task.started`,
`task.completed`, and `task.reviewed`. They can be combined in a definition
and use a target chosen by the mission author.

```json
{
  "id": "review-job-42",
  "kind": "task.reviewed",
  "target": "daily-report",
  "agent": "Reporting agent"
}
```

A matching event increments one objective. A mission completes once every
objective reaches its count. Each event ID identifies one submission in its
mission. Retrying the same payload returns current progress without counting
it again. Reusing that ID with different data returns `409`. An event that
matches no objective returns `422`. The agent name is a display label
provided by the caller and the key authorizes the request.

The API keeps an independent board per environment ID. Its keys are shared across
those boards in this pilot. It supports
authoring and progress reads through the API. Agents are launched and managed
by the operator's own service. The mission
store uses `missions.json` in `ULTIMA_DATA_DIR` and expects one API
writer process per data directory. The mission API requires server keys
even when the client was deployed separately through GitHub Pages.
