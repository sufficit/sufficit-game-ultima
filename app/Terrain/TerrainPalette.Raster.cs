using System.Diagnostics;

namespace Ultima.Terrain;

internal sealed partial class TerrainPalette
{
    // The same planes, painted some rows at a time so that one chunk can be spread over several frames.
    // The surface and the paints must not change in between: whoever edits the ground discards the raster.
    internal sealed class Raster(TerrainPalette palette, int cx, int cz, int samples, int gutter, bool detailed)
    {
        private readonly int _side = samples + 2 * gutter;
        private readonly Paint[] _paints = palette.PaintsTouchingChunk(cx * TerrainSurface.Chunk - TerrainSurface.Chunk / 2,
            cz * TerrainSurface.Chunk - TerrainSurface.Chunk / 2, TerrainSurface.Chunk, gutter * ((double)TerrainSurface.Chunk / samples));
        private int _row;

        internal int X => cx;
        internal int Z => cz;
        internal byte[] Data { get; } = new byte[(samples + 2 * gutter) * (samples + 2 * gutter) * (detailed ? 12 : 4)];

        // Returns whether every row is painted.
        internal bool Advance(int rows)
        {
            var last = _row + Math.Min(rows, _side - _row);
            palette.PaintRows(Data, cx, cz, samples, gutter, detailed, _paints, _row, last);
            _row = last;
            return _row == _side;
        }

        // The same, stopping early once the time is spent. Paints at least one row, so it always ends.
        internal bool Advance(int rows, double milliseconds)
        {
            var start = Stopwatch.GetTimestamp();
            for (var painted = 0; painted < rows; painted++)
            {
                if (Advance(1)) return true;
                if (Stopwatch.GetElapsedTime(start).TotalMilliseconds >= milliseconds) break;
            }
            return false;
        }
    }
}
