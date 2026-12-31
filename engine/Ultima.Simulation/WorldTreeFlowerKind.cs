using System.Numerics;

namespace Ultima.Terrain;

/// <summary>One kind of tree that sheds flowers, and its flowers.</summary>
internal sealed record WorldTreeFlowerKind(string Asset, Vector3 Color, WorldFallingFlowers Flowers);
