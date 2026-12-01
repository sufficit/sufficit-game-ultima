# Avatar complexions

## Investigation

Every player wore the same light skin image, tinted by the profile's tone. A dark tone multiplied a light image:
lips, palms and nails kept a light complexion's contrast, and the tint clamp limited how far a tone could go.

The profile has a skin colour but no sex or age, so only complexion can be chosen from it.

## Changes

- Two more MakeHuman CC0 skin images, medium and dark, as separate 2048 px JPEG files (389 KB and 309 KB).
- The game picks the image whose mean colour is nearest the profile's tone, fetches it with the same SHA-256
  verification and cache as the avatar files, and tints it relative to its own mean. The light image stays in
  the avatar file, so the default profile downloads nothing more.
- A failed fetch falls back to the image in the avatar file.

## Validation

- Local build: the game started with a dark tone in the body profile reports `character.skin-dark` as the skin
  image in the main and worker renderers, without errors. Close-ups of the dark and medium complexions.
- RulesSmoke and `node --test tests/*.test.mjs` pass; E2E `outfit-preview` (main) passes with the default profile.

## Limitations

- Male, young images only: the profile has no sex or age to choose by, and the body shape is one.
- Three complexions; tones between them are a tint of the nearest.
- Not checked in the Graphics renderer.
