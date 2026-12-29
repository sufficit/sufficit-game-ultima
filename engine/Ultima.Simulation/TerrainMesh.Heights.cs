using System.Diagnostics;
using static Ultima.Terrain.TerrainSurface;

namespace Ultima.Terrain;

internal static partial class TerrainMesh
{
    /// <summary>
    /// The height grid of one chunk with one sample of border, and the finer samples around its excavations, taken some
    /// at a time so that a chunk can be spread over several frames. A change of the surface in between starts again.
    /// </summary>
    internal sealed class Heights(TerrainSurface surface, int cx, int cz)
    {
        internal const int Side = Row + 2;
        // The fine grid reaches one coarse step past the chunk: the normals at its edge need it.
        private const int FineSide = FineCells + 2 * DetailSplit + 1;
        private readonly double[] _values = new double[Side * Side];
        private readonly double _x0 = cx * Chunk - Chunk / 2, _z0 = cz * Chunk - Chunk / 2;
        private int _row, _cell, _sampled;
        private int _revision = surface.Revision;
        private double[]? _fine;

        internal int X => cx;
        internal int Z => cz;

        /// <summary>The cells refined around excavations, with one cell of border; null when there are none.</summary>
        internal bool[]? Mask { get; private set; }

        internal bool Ready => _row == Side && _revision == surface.Revision && (Mask is null || _cell == Cells * Cells);

        /// <summary>Samples that many rows of the grid or, once it is complete, about as many fine samples.</summary>
        internal void Advance(int rows)
        {
            if (_revision == surface.Revision && _row == Side) AdvanceFine(rows * Side);
            else AdvanceGrid(rows);
        }

        /// <summary>
        /// The same, a row at a time, stopping early once the time is spent. At least one row is always taken, so a slow
        /// machine still finishes.
        /// </summary>
        internal void Advance(int rows, double milliseconds)
        {
            var start = Stopwatch.GetTimestamp();
            for (var taken = 0; taken < rows && !Ready; taken++)
            {
                Advance(1);
                if (Stopwatch.GetElapsedTime(start).TotalMilliseconds >= milliseconds) break;
            }
        }

        /// <summary>The whole grid. Fine samples still missing are taken when <see cref="Fine"/> asks for them.</summary>
        internal double[] Complete()
        {
            AdvanceGrid(Side);
            return _values;
        }

        private void AdvanceGrid(int rows)
        {
            if (_revision != surface.Revision) (_row, _revision) = (0, surface.Revision);
            if (_row == Side) return;
            var last = _row + Math.Min(rows, Side - _row);
            for (; _row < last; _row++)
            for (var i = 0; i < Side; i++)
                _values[_row * Side + i] = surface.Height(_x0 + (i - 1) * Step, _z0 + (_row - 1) * Step);
            if (_row < Side) return;
            _cell = 0;
            Mask = DetailMask(surface, _x0, _z0);
            _fine = Mask is null ? null : new double[FineSide * FineSide];
            if (_fine is not null) Array.Fill(_fine, double.NaN);
        }

        // Visits the refined cells and the ones beside them, whose shared edges and centre are fine too.
        private void AdvanceFine(int samples)
        {
            if (Mask is null) return;
            for (_sampled = 0; _cell < Cells * Cells && _sampled < samples; _cell++)
            {
                int i = _cell % Cells, j = _cell / Cells;
                int x = i * DetailSplit, z = j * DetailSplit;
                if (Refined(i, j))
                {
                    for (var dz = 0; dz <= DetailSplit; dz++)
                    for (var dx = 0; dx <= DetailSplit; dx++)
                        Vertex(x + dx, z + dz);
                    continue;
                }
                bool top = Refined(i, j - 1), right = Refined(i + 1, j), bottom = Refined(i, j + 1), left = Refined(i - 1, j);
                if (!(top || right || bottom || left)) continue;
                Vertex(x + DetailSplit / 2, z + DetailSplit / 2);
                for (var t = 1; t < DetailSplit; t++)
                {
                    if (top) Vertex(x + t, z);
                    if (right) Vertex(x + DetailSplit, z + t);
                    if (bottom) Vertex(x + t, z + DetailSplit);
                    if (left) Vertex(x, z + t);
                }
            }
        }

        private bool Refined(int i, int j) => Mask![(j + 1) * MaskSide + i + 1];

        // What a fine vertex reads: its height and the four around it, for the normal.
        private void Vertex(int ix, int iz)
        {
            // The coarse grid's own vertices are already complete.
            if (ix % DetailSplit == 0 && iz % DetailSplit == 0) return;
            Fine(ix, iz);
            Fine(ix + DetailSplit, iz);
            Fine(ix - DetailSplit, iz);
            Fine(ix, iz + DetailSplit);
            Fine(ix, iz - DetailSplit);
        }

        /// <summary>The height at a fine grid point, sampled once: neighbouring vertices share most of theirs.</summary>
        internal double Fine(int ix, int iz)
        {
            if (ix % DetailSplit == 0 && iz % DetailSplit == 0)
                return _values[(iz / DetailSplit + 1) * Side + ix / DetailSplit + 1];
            ref var height = ref _fine![(iz + DetailSplit) * FineSide + ix + DetailSplit];
            if (!double.IsNaN(height)) return height;
            _sampled++;
            return height = surface.Height(_x0 + ix * Step / DetailSplit, _z0 + iz * Step / DetailSplit);
        }
    }
}
