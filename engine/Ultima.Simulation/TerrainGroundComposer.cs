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
        var sampleTaps = new (int Low, int High, double Weight)[size];
        var scale = (double)samples / size;
        for (var x = 0; x < size; x++) sampleTaps[x] = Taps((x + .5) * scale - .5, samples);

        // Several output rows read the same two source rows, so each source row is filtered horizontally once:
        // the colour and one mask per material, then the three colours of the lawn tile.
        var stride = 3 + materials;
        var upper = new double[size * stride];
        var lower = new double[size * stride];
        int upperRow = -1, lowerRow = -1;
        var lawnRows = lawn ? new double[tileSize][] : [];
        var result = new byte[size * size * 4];
        Span<double> colour = stackalloc double[3];
        for (var y = 0; y < size; y++)
        {
            var (y0, y1, ty) = sampleTaps[y];
            if (y0 != upperRow && y0 == lowerRow) (upper, lower, upperRow, lowerRow) = (lower, upper, lowerRow, upperRow);
            if (y0 != upperRow) FilterPalette(planes, samples, materials, upperRow = y0, sampleTaps, upper);
            if (y1 != lowerRow) FilterPalette(planes, samples, materials, lowerRow = y1, sampleTaps, lower);
            var detailY = lawn ? LawnTaps(origin!.Value.Z + (y + .5) * metresPerPixel, tileSize) : default;
            var lawnUpper = lawn ? lawnRows[detailY.Low] ??= FilterLawn(lawnTile, tileSize, detailY.Low, xTaps) : [];
            var lawnLower = lawn ? lawnRows[detailY.High] ??= FilterLawn(lawnTile, tileSize, detailY.High, xTaps) : [];
            var tileRow = y % tileSize * tileSize;
            for (var x = 0; x < size; x++)
            {
                var i = x * stride;
                for (var c = 0; c < 3; c++) colour[c] = Mix(upper[i + c], lower[i + c], ty);
                for (var m = 0; m < materials; m++)
                {
                    var mask = Mix(upper[i + 3 + m], lower[i + 3 + m], ty) / 255;
                    var tile = tiles.Slice((tileRow + x % tileSize) * 4 + m * tileBytes, 4);
                    var alpha = mask * tile[3] / 255;
                    if (alpha == 0) continue;
                    for (var c = 0; c < 3; c++) colour[c] += (tile[c] - colour[c]) * alpha;
                }
                if (lawn)
                {
                    var alpha = Math.Min(1, Mix(upper[i + 3], lower[i + 3], ty) * 1.30 / 255) * .93;
                    if (alpha > 0)
                    {
                        var l = x * 3;
                        colour[0] += (.95 * Mix(lawnUpper[l], lawnLower[l], detailY.Weight) - colour[0]) * alpha;
                        colour[1] += (1.12 * Mix(lawnUpper[l + 1], lawnLower[l + 1], detailY.Weight) - colour[1]) * alpha;
                        colour[2] += (.94 * Mix(lawnUpper[l + 2], lawnLower[l + 2], detailY.Weight) - colour[2]) * alpha;
                    }
                }
                var o = (y * size + x) * 4;
                for (var c = 0; c < 3; c++) result[o + c] = (byte)Math.Clamp(Math.Round(colour[c]), 0, 255);
                result[o + 3] = 255;
            }
        }
        return result;
    }

    private static void FilterPalette(ReadOnlySpan<byte> planes, int samples, int materials, int row, (int Low, int High, double Weight)[] taps, double[] target)
    {
        var plane = samples * samples * 4;
        var start = row * samples * 4;
        var o = 0;
        foreach (var (low, high, weight) in taps)
        {
            int a = start + low * 4, b = start + high * 4;
            for (var c = 0; c < 3; c++) target[o++] = Mix(planes[a + c], planes[b + c], weight);
            for (var m = 1; m <= materials; m++) target[o++] = Mix(planes[m * plane + a + 3], planes[m * plane + b + 3], weight);
        }
    }

    private static double[] FilterLawn(ReadOnlySpan<byte> tile, int tileSize, int row, (int Low, int High, double Weight)[] taps)
    {
        var target = new double[taps.Length * 3];
        var start = row * tileSize * 4;
        var o = 0;
        foreach (var (low, high, weight) in taps)
            for (var c = 0; c < 3; c++) target[o++] = Mix(tile[start + low * 4 + c], tile[start + high * 4 + c], weight);
        return target;
    }

    private static double Mix(double from, double to, double weight) => from + (to - from) * weight;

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
}
