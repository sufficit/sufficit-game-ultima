namespace Ultima.Terrain;

internal sealed partial class TerrainVisibleGround
{
    // Vertex positions (x, y, z) and, for refined chunks, the triangle indices and the first index of each cell.
    private sealed record Mesh(float[] Positions, int[]? Indices, int[]? Starts);
}
