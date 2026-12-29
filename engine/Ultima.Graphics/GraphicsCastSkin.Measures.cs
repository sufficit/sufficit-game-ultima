using System.Numerics;
using Sufficit.Graphics;

namespace Ultima.Terrain.Graphics;

// Readings of the dressed avatar for the browser scenarios; nothing here runs in a normal frame.
internal sealed partial class GraphicsCastSkin
{
    /// <summary>The drawn layers with the material name the file gives them.</summary>
    internal IEnumerable<(string Name, Node Node, MeshPrimitive Primitive)> Layers()
    {
        foreach (var (node, original) in _meshes)
        {
            if (!node.Visible || node.Mesh is not { } mesh) continue;
            for (var i = 0; i < mesh.Primitives.Count && i < original.Primitives.Count; i++)
                yield return (original.Primitives[i].Material?.Name ?? "", node, mesh.Primitives[i]);
        }
    }

    /// <summary>The morph weights a fabric slot (0 shirt, 1 trousers) is drawn with, or null without that fabric.</summary>
    internal float[]? FabricWeights(int slot)
    {
        foreach (var (node, fabric) in _fabrics)
            if (fabric == slot) return node.MorphWeights;
        return null;
    }

    /// <summary>Visits every drawn vertex in actor space, after the garment morphs and the skeleton.</summary>
    internal void VisitVertices(Action<Vector3> visit)
    {
        foreach (var (_, node, primitive) in Layers())
        {
            if (node.Skin is not { } skin || primitive.Joints is not { } joints || primitive.Weights is not { } weights) continue;
            var matrices = new Matrix4x4[skin.Joints.Count];
            skin.ComputeJointMatrices(_actor, matrices);
            var used = new bool[primitive.VertexCount];
            foreach (var index in primitive.GetTriangleIndices()) used[index] = true;
            for (var v = 0; v < used.Length; v++)
            {
                if (!used[v]) continue;
                var point = primitive.Positions[v];
                if (node.MorphWeights is { } morphs)
                    for (var t = 0; t < morphs.Length && t < primitive.Targets.Count; t++)
                        if (morphs[t] != 0 && primitive.Targets[t].Positions is { } offsets) point += offsets[v] * morphs[t];
                var (joint, weight) = (joints[v], weights[v]);
                visit(Vector3.Transform(point, matrices[joint.J0]) * weight.X + Vector3.Transform(point, matrices[joint.J1]) * weight.Y +
                    Vector3.Transform(point, matrices[joint.J2]) * weight.Z + Vector3.Transform(point, matrices[joint.J3]) * weight.W);
            }
        }
    }
}
