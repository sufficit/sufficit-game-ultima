namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    private sealed record PaintedChunk(byte[] Planes, TerrainGroundBlend? Blend);
}
