using static Ultima.Terrain.TerrainSurface;

namespace Ultima.Terrain;

internal static partial class TerrainMesh
{
    /// <summary>
    /// The height grid of one chunk with one sample of border, taken some rows at a time so that a chunk can be spread
    /// over several frames. A change of the surface in between starts the grid again.
    /// </summary>
    internal sealed class Heights(TerrainSurface surface, int cx, int cz)
    {
        internal const int Side = Row + 2;
        private readonly double[] _values = new double[Side * Side];
        private int _row;
        private int _revision = surface.Revision;

        internal int X => cx;
        internal int Z => cz;

        internal bool Ready => _row == Side && _revision == surface.Revision;

        internal void Advance(int rows)
        {
            if (_revision != surface.Revision) (_row, _revision) = (0, surface.Revision);
            var x0 = cx * Chunk - Chunk / 2;
            var z0 = cz * Chunk - Chunk / 2;
            var last = _row + Math.Min(rows, Side - _row);
            for (; _row < last; _row++)
            for (var i = 0; i < Side; i++)
                _values[_row * Side + i] = surface.Height(x0 + (i - 1) * Step, z0 + (_row - 1) * Step);
        }

        internal double[] Complete()
        {
            Advance(Side);
            return _values;
        }
    }
}
