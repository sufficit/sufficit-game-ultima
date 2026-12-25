using System.Numerics;
using Sufficit.Graphics;

namespace Ultima.Terrain.Graphics;

/// <summary>Reads the triangles of drawn meshes into the engine's <see cref="ObstacleShape"/>.</summary>
internal static class GraphicsObstacleShape
{
    internal static ObstacleShape From(Mesh mesh)
    {
        var triangles = new List<Vector3>();
        Collect(mesh, Matrix4x4.Identity, triangles);
        return new(triangles);
    }

    /// <summary>Every mesh under a node, relative to the node's own transform.</summary>
    internal static ObstacleShape From(Node root)
    {
        var triangles = new List<Vector3>();
        if (Matrix4x4.Invert(root.WorldMatrix, out var toLocal))
            foreach (var part in root.Traverse())
                if (part.Mesh is { } mesh) Collect(mesh, part.WorldMatrix * toLocal, triangles);
        return new(triangles);
    }

    private static void Collect(Mesh mesh, Matrix4x4 matrix, List<Vector3> triangles)
    {
        foreach (var primitive in mesh.Primitives)
        {
            if (primitive.Topology is not (PrimitiveTopology.Triangles or PrimitiveTopology.TriangleStrip or PrimitiveTopology.TriangleFan)) continue;
            foreach (var index in primitive.GetTriangleIndices()) triangles.Add(Vector3.Transform(primitive.Positions[index], matrix));
        }
    }
}
