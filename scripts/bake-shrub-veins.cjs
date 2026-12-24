// Draws the leaf veins of game-shrub-material.js into the Bilberry Bush color atlas, once, for the Graphics scene.
// Usage: node scripts/bake-shrub-veins.cjs <basis folder of Sufficit.Graphics.WebGpu> <output rgba file>
// Then: convert -size 512x512 -depth 8 rgba:<output> -quality 90 -define webp:alpha-quality=100 -define webp:method=6
//       -define webp:exact=true assets/foliage/bilberry-veins.webp, and update ShrubVeinsHash.
const fs = require('node:fs');
const path = require('node:path');
const [basis, output] = process.argv.slice(2);
const script = path.join(path.resolve(basis), 'basis_transcoder.js');
const BASIS = new Function('require', '__filename', '__dirname', 'module', 'exports',
    fs.readFileSync(script, 'utf8') + ';return BASIS;')(require, script, path.dirname(script), { exports: {} }, {});

const fract = (x) => x - Math.floor(x);
const smoothstep = (a, b, x) => { const t = Math.min(1, Math.max(0, (x - a) / (b - a))); return t * t * (3 - 2 * t); };

// bilberryLeafDetail at a close view, where one screen pixel covers about half a texel.
function detail(u, v, footprint) {
    const x = fract(u * 4), y = fract((v - 0.145) / 0.428);
    const across = Math.abs(x - 0.51 + 0.028 * Math.sin(y * 6.2832));
    const visible = (1 - smoothstep(0.045, 0.14, footprint)) * smoothstep(0.145, 0.17, v);
    const interior = (1 - smoothstep(0.25, 0.44, across)) * smoothstep(0, 0.15, y) * (1 - smoothstep(0.84, 1, y));
    const midrib = 1 - smoothstep(0.013, 0.055 + footprint, across);
    const ribs = 1 - smoothstep(0.038, 0.15 + footprint, Math.abs(fract(y * 7 + across * (1.75 + y * 1.05)) - 0.5));
    const grain = Math.sin(x * 35 + y * 31) * Math.sin(y * 58 - x * 17);
    return 1 + visible * interior * (0.28 * midrib + 0.22 * ribs - 0.10 + grain * 0.055);
}

(async () => {
    const glb = fs.readFileSync(path.join(__dirname, '../assets/glb/scenery.bush.glb'));
    const length = glb.readUInt32LE(12), json = JSON.parse(glb.toString('utf8', 20, 20 + length));
    const view = json.bufferViews[json.images.find((image) => image.name === 'bilberry_color_512').bufferView];
    const start = 28 + length + (view.byteOffset ?? 0);
    const module = await BASIS({ wasmBinary: fs.readFileSync(path.join(basis, 'basis_transcoder.wasm')) });
    module.initializeBasis();
    const file = new module.KTX2File(new Uint8Array(glb.subarray(start, start + view.byteLength)));
    if (!file.isValid() || !file.startTranscoding()) throw new Error('The atlas is not a readable KTX2 file.');
    const width = file.getWidth(), height = file.getHeight(), rgba = 13;
    const pixels = new Uint8Array(file.getImageTranscodedSizeInBytes(0, 0, 0, rgba));
    if (!file.transcodeImage(pixels, 0, 0, 0, rgba, 0, -1, -1)) throw new Error('The atlas could not be transcoded.');
    for (let y = 0; y < height; y++)
        for (let x = 0; x < width; x++) {
            const at = (y * width + x) * 4, factor = detail((x + 0.5) / width, (y + 0.5) / height, 0.5 / 128 / 0.428);
            for (let c = 0; c < 3; c++) pixels[at + c] = Math.min(255, Math.round(pixels[at + c] * factor));
        }
    fs.writeFileSync(output, pixels);
})().catch((error) => { console.error(error); process.exit(1); });
