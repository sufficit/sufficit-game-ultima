namespace Ultima.Terrain;

// Composes the detailed ground texture of a chunk as the Babylon.js game does on a canvas: the palette scaled up with
// bilinear filtering, then each ground material tile (grass, dirt) repeated over it and blended by its palette mask.
// Input: the planes of TerrainPalette.Rasterize(detailed: true), the colour plane then one alpha mask per material.
internal static class TerrainGroundComposer
{
    internal static byte[] Compose(ReadOnlySpan<byte> planes, int samples, ReadOnlySpan<byte> tiles, int tileSize, int materials, int size, (double X, double Z)? origin = null, double metresPerPixel = 0)
    {
        var plane = samples * samples * 4;
        var tileBytes = tileSize * tileSize * 4;
        if (planes.Length < plane * (materials + 1) || tiles.Length < tileBytes * materials)
            throw new ArgumentException("The palette planes or the material tiles are too short.");
        // The optional lawn atlas has no extra palette plane. It reuses the grass coverage.
        var lawn = origin.HasValue && tiles.Length >= tileBytes * (materials + 1);
        var lawnTile = lawn ? tiles.Slice(tileBytes * materials, tileBytes) : default;
        var xTaps = lawn ? new (int Low, int High, double Weight)[size] : [];
        if (origin is { } start)
            for (var x = 0; x < xTaps.Length; x++) xTaps[x] = LawnTaps(start.X + (x + .5) * metresPerPixel, tileSize);
        var result = new byte[size * size * 4];
        var scale = (double)samples / size;
        Span<double> colour = stackalloc double[4];
        for (var y = 0; y < size; y++)
        {
            var (y0, y1, ty) = Taps((y + .5) * scale - .5, samples);
            var detailY = lawn ? LawnTaps(origin!.Value.Z + (y + .5) * metresPerPixel, tileSize) : default;
            for (var x = 0; x < size; x++)
            {
                var (x0, x1, tx) = Taps((x + .5) * scale - .5, samples);
                for (var c = 0; c < 3; c++) colour[c] = Bilinear(planes, samples, x0, x1, y0, y1, tx, ty, c);
                for (var m = 0; m < materials; m++)
                {
                    var mask = Bilinear(planes[((m + 1) * plane)..], samples, x0, x1, y0, y1, tx, ty, 3) / 255;
                    var t = ((y % tileSize) * tileSize + x % tileSize) * 4 + m * tileBytes;
                    var alpha = mask * tiles[t + 3] / 255;
                    for (var c = 0; c < 3; c++) colour[c] += (tiles[t + c] - colour[c]) * alpha;
                }
                if (lawn)
                {
                    var coverage = Bilinear(planes[plane..], samples, x0, x1, y0, y1, tx, ty, 3);
                    var alpha = Math.Min(1, coverage * 1.30 / 255) * .93;
                    if (alpha > 0)
                    {
                        var detailX = xTaps[x];
                        for (var c = 0; c < 3; c++)
                        {
                            var tint = c switch { 0 => .95, 1 => 1.12, _ => .94 };
                            var value = tint * Bilinear(lawnTile, tileSize, detailX.Low, detailX.High,
                                detailY.Low, detailY.High, detailX.Weight, detailY.Weight, c);
                            colour[c] += (value - colour[c]) * alpha;
                        }
                    }
                }
                var o = (y * size + x) * 4;
                for (var c = 0; c < 3; c++) result[o + c] = (byte)Math.Clamp(Math.Round(colour[c]), 0, 255);
                result[o + 3] = 255;
            }
        }
        return result;
    }

    // The Babylon lawn texture repeats every 1.4 m in world space. Wrap both neighbouring texels
    // so filtered samples agree in adjacent chunks' gutters and at the period boundary.
    private static (int Low, int High, double Weight) LawnTaps(double position, int size)
    {
        var metres = position / 1.4;
        var pixel = (metres - Math.Floor(metres)) * size - .5;
        var before = (int)Math.Floor(pixel);
        return ((before + size) % size, (before + 1) % size, pixel - before);
    }

    // Neighbouring texels and weight for a source coordinate, clamped to the edge as canvas drawImage does.
    private static (int Low, int High, double Weight) Taps(double coordinate, int samples)
    {
        var low = (int)Math.Floor(coordinate);
        var weight = coordinate - low;
        return (Math.Clamp(low, 0, samples - 1), Math.Clamp(low + 1, 0, samples - 1), weight);
    }

    private static double Bilinear(ReadOnlySpan<byte> image, int samples, int x0, int x1, int y0, int y1, double tx, double ty, int channel)
    {
        double a = image[(y0 * samples + x0) * 4 + channel], b = image[(y0 * samples + x1) * 4 + channel];
        double c = image[(y1 * samples + x0) * 4 + channel], d = image[(y1 * samples + x1) * 4 + channel];
        var top = a + (b - a) * tx;
        var bottom = c + (d - c) * tx;
        return top + (bottom - top) * ty;
    }
}
