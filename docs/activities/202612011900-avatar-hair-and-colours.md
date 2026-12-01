# Avatar hair, eyebrows, eyelashes and profile colours

## Investigation

After the skin and eyes the avatar was still bald, with no eyebrows or eyelashes, and ignored the profile's
hair and eye colours.

MakeHuman parts cannot be placed from their OBJ alone. Each OBJ is an authoring pose at its own scale: the hair
stood 11 cm above the scalp with the translation that fits the eyes. The part's `.mhclo` file gives every vertex
as a mix of three base-mesh vertices plus an offset scaled by reference distances.

Placed that way the hair and eyebrows still sank into the skin in places, most visibly a bare patch at the back
of the head: this body's head is slightly larger than MakeHuman's base mesh.

## Changes

- `avatar-part` adds a textured part bound to the head joint, placed through its `.mhclo` on MakeHuman's base
  mesh, with an optional clearance that lifts vertices out of the skin (835 of 2,061 hair vertices, all 126
  eyebrow vertices).
- Both avatar files gained eyebrows (192 triangles), eyelashes (368) and short hair (3,344), from MakeHuman's
  CC0 pack. Hair is alpha-tested; eyebrows and eyelashes are blended.
- Hair and eyebrow images are grey and drawn in the profile's hair colour.
- The eye image's saturated pixels take the profile's eye colour at load; white, veins and pupil stay.
- Each avatar file is now 2.7 MB.

## Validation

- Local build, main renderer: close-ups of head, face and back. The tinted eye image is the one in use and both
  hair materials carry the profile colour.
- E2E `outfit-preview`, `outfit-posture`, `poses` (main) and `outfit-preview` (worker) pass.
- RulesSmoke and `node --test tests/*.test.mjs` pass.

## Limitations

- One hairstyle for every player.
- Parts are rigid on the head: eyebrows and eyelids do not move.
- With the hood variant the hair is not hidden or flattened under a raised hood; the hood rests lowered.
- Not checked in the Graphics renderer.
