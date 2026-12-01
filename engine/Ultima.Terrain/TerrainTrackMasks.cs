namespace Ultima.Terrain;

// Boot print atlas (moved from game-path-effects.js): four variants side by side, each feathering two pressure zones
// (forefoot and heel) into the soil, with coarse and fine grain breaking the edge and scattered raised grit.
internal static class TerrainTrackMasks
{
    internal const int Width = 64, Height = 128, Variants = 4;

    internal static int Grain(int x, int y, int seed)
    {
        unchecked
        {
            var bits = (x + seed * 71) * 1597334677 ^ (y + seed * 29) * (int)3812015801u;
            return (bits ^ (int)((uint)bits >> 16)) & 255;
        }
    }

    /// <summary>RGBA pixels of the atlas, Width × Variants wide and Height tall.</summary>
    internal static byte[] Rasterize()
    {
        var atlasWidth = Width * Variants;
        var pixels = new byte[atlasWidth * Height * 4];
        for (var variant = 0; variant < Variants; variant++)
        for (var y = 0; y < Height; y++)
        for (var x = 0; x < Width; x++)
        {
            double u = (x + .5) / Width * 2 - 1, v = (y + .5) / Height;
            var grain = Grain(x, y, variant + 1) / 255.0;
            var coarse = Grain(x >> 2, y >> 2, variant + 1) / 255.0;
            var forefoot = 1 - Math.Sqrt(Math.Pow((u + .08) / .66, 2) + Math.Pow((v - .32) / .27, 2));
            var heel = .90 - Math.Sqrt(Math.Pow((u - .08) / .52, 2) + Math.Pow((v - .73) / .20, 2));
            var pressure = Math.Max(forefoot, heel);
            var edge = Math.Clamp((pressure + (coarse - .5) * .24) / .64, 0, 1);
            var depression = edge * edge * (3 - 2 * edge) * (.28 + coarse * .27 + grain * .20);
            // Only scattered grains on the disturbed edge catch light.
            var ridge = Math.Max(0, 1 - Math.Abs(pressure - .30) / .24);
            var raised = ridge * Math.Max(0, .70 * coarse + .30 * grain - .21) * (1.04 + u * .22);
            var alpha = Math.Max(depression, raised);
            var grit = alpha > 0 ? raised / alpha * (.68 + grain * .32) : 0;
            var pixel = (y * atlasWidth + variant * Width + x) * 4;
            pixels[pixel] = Channel(89 * grit);
            pixels[pixel + 1] = Channel(79 * grit);
            pixels[pixel + 2] = Channel(66 * grit);
            pixels[pixel + 3] = (byte)Math.Floor(alpha * 255 + .5);
        }
        return pixels;
    }

    // As a canvas ImageData channel: clamp, then round half to even.
    private static byte Channel(double value) => (byte)Math.Round(Math.Clamp(value, 0, 255));
}
