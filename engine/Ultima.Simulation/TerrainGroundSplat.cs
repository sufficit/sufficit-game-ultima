namespace Ultima.Terrain;

// Weights of the ground layers of a chunk, which the GPU blends per pixel: the chunk's palette colour (red), the grass
// tile (green), the stony dirt (blue) and the lawn surface (alpha). They give the result of painting grass, dirt and
// lawn over the palette in that order, with the stony dirt as strong as in the Babylon.js game (game-ground-lawn.js).
// Input: the planes of TerrainPalette.Rasterize(detailed: true), the colour plane
// then one alpha mask per material (grass, dirt).
internal static class TerrainGroundSplat
{
    /// <summary>Metres one repeat of the lawn surface covers, as in the Babylon.js game.</summary>
    internal const double LawnMetres = 1.4;

    /// <summary>Metres one repeat of the stony dirt covers, as in the Babylon.js game.</summary>
    internal const double StonyMetres = 2.2;

    /// <summary>Metres one repeat of the grass tile covers.</summary>
    internal const double TileMetres = 4;

    internal static byte[] Weights(ReadOnlySpan<byte> planes, int samples, bool lawn)
    {
        var plane = samples * samples * 4;
        if (planes.Length < plane * 3) throw new ArgumentException("The palette planes are too short.", nameof(planes));
        var result = new byte[plane];
        for (var i = 0; i < plane; i += 4)
        {
            double grass = planes[plane + i + 3] / 255d, dirt = planes[2 * plane + i + 3] / 255d;
            // The Babylon.js game lays the stones over a plain dirt tile; here they also take that tile's small remainder.
            dirt = 1 - (1 - Math.Min(1, dirt * 1.386) * .95) * (1 - dirt);
            var cover = lawn ? Math.Min(1, grass * 1.30) * .93 : 0;
            var top = (int)Math.Round(cover * 255);
            var middle = Math.Min(255 - top, (int)Math.Round((1 - cover) * dirt * 255));
            var low = Math.Min(255 - top - middle, (int)Math.Round((1 - cover) * (1 - dirt) * grass * 255));
            result[i] = (byte)(255 - top - middle - low);
            result[i + 1] = (byte)low;
            result[i + 2] = (byte)middle;
            result[i + 3] = (byte)top;
        }
        return result;
    }

    /// <summary>
    /// Where in its repeat (0 to 1) a tile starts at a chunk's smallest edge, so the pattern continues across chunks
    /// even when the chunk is not a whole number of repeats.
    /// </summary>
    internal static double Phase(int chunk, double metres)
    {
        var repeats = (chunk - .5) * TerrainSurface.Chunk / metres;
        return repeats - Math.Floor(repeats);
    }
}
