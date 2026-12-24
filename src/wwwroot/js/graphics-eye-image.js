// Decodes the avatar's eye image for the Sufficit.Graphics game scene: the browser decodes the JPEG, C# tints the iris
// (GraphicsIris). Works in the rendering worker and on the main thread. Square RGBA texels; empty when unavailable,
// and the avatar then keeps the brown iris of its own file.
export async function loadEyeImage(base) {
    try {
        const response = await fetch(new URL('assets/characters/eyes.jpg', base));
        if (!response.ok) return new Uint8Array(0);
        const bitmap = await createImageBitmap(await response.blob(), { colorSpaceConversion: 'none' });
        const { width, height } = bitmap;
        const context = new OffscreenCanvas(width, height).getContext('2d', { willReadFrequently: true });
        context.drawImage(bitmap, 0, 0);
        bitmap.close();
        return new Uint8Array(context.getImageData(0, 0, width, height).data.buffer);
    } catch (error) {
        console.warn('[eyes]', error?.message ?? error);
        return new Uint8Array(0);
    }
}
