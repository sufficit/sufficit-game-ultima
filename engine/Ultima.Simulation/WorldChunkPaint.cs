namespace Ultima.Terrain;

/// <summary>
/// The finished paint of one ground chunk: its colour planes, the weights of its tiles (null while the ground has no
/// tiles) and the heights sampled with it.
/// </summary>
internal sealed record WorldChunkPaint(byte[] Planes, TerrainGroundBlend? Blend, TerrainMesh.Heights Heights);
