namespace Ultima.Terrain;

// Cells of the editable world map. The server (authoritative jobs and tiles) and the browser engine share this file,
// so both sides agree on the cell size.
internal static class TerrainMapGrid
{
    internal const double CellSize = 4;

    // Nearest cell, rounding halves to even.
    internal static (long X, long Z) CellOf(double x, double z) =>
        ((long)Math.Round(x / CellSize, MidpointRounding.ToEven), (long)Math.Round(z / CellSize, MidpointRounding.ToEven));

    internal static (double X, double Z) CellCenter(long cx, long cz) => (cx * CellSize, cz * CellSize);
}
