using System.Numerics;

namespace Ultima.Terrain;

/// <summary>
/// One batch of hair ribbons. Every strand has the same number of vertices. The weights of a vertex are for the head,
/// the bend, the clump on the strand's side and the strand's flutter phase, in that order.
/// </summary>
internal sealed record WorldHairRibbonMesh(Vector3[] Positions, Vector3[] Normals, Vector4[]? Tangents, Vector4[] Colors,
    Vector4[] Weights, uint[] Indices, (bool Left, int Phase)[] Strands);
