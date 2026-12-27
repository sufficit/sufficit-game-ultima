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

    /// <summary>Metres one repeat of the stone grain on dug ground covers, as in the Babylon.js game.</summary>
    internal const double GrainMetres = .65;

    /// <summary>
    /// How far the stone grain moves across a chunk (in chunk widths) at a height, as in the Babylon.js game, so a cut
    /// wall shows stones instead of the streaks of a pattern laid from above.
    /// </summary>
    internal static (double U, double V) GrainShift(double height) =>
        (.57 * height / TerrainSurface.Chunk, .83 * height / TerrainSurface.Chunk);

    /// <summary>Whether the chunk has dug ground, which the blue channel of the grass plane marks.</summary>
    internal static bool HasCuts(ReadOnlySpan<byte> planes, int samples)
    {
        var plane = samples * samples * 4;
        for (var i = plane + 2; i < 2 * plane; i += 4)
            if (planes[i] != 0) return true;
        return false;
    }

    /// <summary>
    /// The stone grain made from the stony dirt tile: its luminance darkens or lightens the ground by .68 to 1.68, stored
    /// divided by 1.68 so it fits a byte (the layer's colour multiplies it back).
    /// </summary>
    internal static byte[] GrainTile(ReadOnlySpan<byte> stony)
    {
        var result = new byte[stony.Length];
        for (var i = 0; i < stony.Length; i += 4)
        {
            var luminance = (stony[i] * .30 + stony[i + 1] * .55 + stony[i + 2] * .15) / 255;
            result[i] = result[i + 1] = result[i + 2] = (byte)Math.Round((.68 + luminance) / 1.68 * 255);
            result[i + 3] = 255;
        }
        return result;
    }

    // With grain, green is the strength of the stone grain instead of the grass tile, whose share goes to the palette.
    // The grain multiplies the finished blend, so it fades where dirt or lawn cover the palette.
    internal static byte[] Weights(ReadOnlySpan<byte> planes, int samples, bool lawn, bool grain = false)
    {
        var plane = samples * samples * 4;
        if (planes.Length < plane * 3) throw new ArgumentException("The palette planes are too short.", nameof(planes));
        var result = new byte[plane];
        WeighRows(planes, result, samples, lawn, grain, 0, samples);
        return result;
    }

    /// <summary>
    /// The same weights, worked out some rows at a time so that one chunk can be spread over several frames.
    /// The planes must be complete and must not change in between.
    /// </summary>
    internal sealed class Blend(byte[] planes, int samples, bool lawn, bool grain)
    {
        private int _row;

        internal bool Grain => grain;
        internal byte[] Data { get; } = new byte[samples * samples * 4];

        // Returns whether every row is done.
        internal bool Advance(int rows)
        {
            var last = _row + Math.Min(rows, samples - _row);
            WeighRows(planes, Data, samples, lawn, grain, _row, last);
            _row = last;
            return _row == samples;
        }
    }

    private static void WeighRows(ReadOnlySpan<byte> planes, byte[] result, int samples, bool lawn, bool grain, int first, int last)
    {
        var plane = samples * samples * 4;
        for (var i = first * samples * 4; i < last * samples * 4; i += 4)
        {
            double grass = planes[plane + i + 3] / 255d, dirt = planes[2 * plane + i + 3] / 255d;
            // The Babylon.js game lays the stones over a plain dirt tile; here they also take that tile's small remainder.
            dirt = 1 - (1 - Math.Min(1, dirt * 1.386) * .95) * (1 - dirt);
            var cover = lawn ? Math.Min(1, grass * 1.30) * .93 : 0;
            var top = (int)Math.Round(cover * 255);
            var middle = Math.Min(255 - top, (int)Math.Round((1 - cover) * dirt * 255));
            var low = Math.Min(255 - top - middle, (int)Math.Round((1 - cover) * (1 - dirt) * grass * 255));
            if (grain)
            {
                var bare = 255 - top - middle;
                result[i] = (byte)bare;
                low = (int)Math.Round(planes[plane + i + 2] * bare / 255d);
            }
            else result[i] = (byte)(255 - top - middle - low);
            result[i + 1] = (byte)low;
            result[i + 2] = (byte)middle;
            result[i + 3] = (byte)top;
        }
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
