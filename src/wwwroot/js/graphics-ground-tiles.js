// Decodes the ground material tiles (grass, dirt, lawn) for the Sufficit.Graphics game scene: the browser decodes WebP,
// C# composes the chunk textures (TerrainGroundComposer). Works in the rendering worker and on the main thread.
// Tiles are 64 by 64 texels, with repetition chosen by the terrain composer.
export const tileSize = 64;

export async function loadGroundTiles(base) {
    const names = ['grass', 'dirt', 'lawn'];
    const tiles = new Uint8Array(names.length * tileSize * tileSize * 4);
    const canvas = new OffscreenCanvas(tileSize, tileSize);
    const context = canvas.getContext('2d', { willReadFrequently: true });
    for (let i = 0; i < names.length; i++) {
        const response = await fetch(new URL('terrain/' + names[i] + '.webp', base));
        if (!response.ok) {
            if (names[i] === "lawn") return tiles.subarray(0, i * tileSize * tileSize * 4);
            throw new Error(names[i] + ": HTTP " + response.status);
        }
        const bitmap = await createImageBitmap(await response.blob(),
            { resizeWidth: tileSize, resizeHeight: tileSize, resizeQuality: 'high' });
        context.clearRect(0, 0, tileSize, tileSize);
        context.drawImage(bitmap, 0, 0);
        tiles.set(context.getImageData(0, 0, tileSize, tileSize).data, i * tileSize * tileSize * 4);
        bitmap.close();
    }
    return tiles;
}
