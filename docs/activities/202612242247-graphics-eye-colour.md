# Eye colour in the Graphics scene

The player's avatar kept the brown iris of its file in the Graphics scene. The iris now takes the eye colour of the
body profile, with the pixel rule already ported in `GraphicsIris` (`tintEyes` in `character-appearance.js`).

- `js/graphics-eye-image.js`: the browser decodes `assets/characters/eyes.jpg`, in the worker or on the main thread.
- `GraphicsGameScene.PlayerEyes.cs`: tints a copy once per avatar and hands it to `GraphicsCastSkin`.
- `eyes.jpg` is the image embedded in both avatar files, byte for byte. If it does not load, the eye stays brown.

## Verification

- `RulesSmoke` (`IrisChecks`) covers the pixel rule. The JavaScript tests cover loading the page and worker modules.
- Not covered: the painted material on the avatar and its look on a real GPU.
