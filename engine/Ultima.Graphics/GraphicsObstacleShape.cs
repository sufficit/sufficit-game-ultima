using System.Numerics;
using Sufficit.Graphics;

namespace Ultima.Terrain.Graphics;

/// <summary>Reads the triangles of drawn meshes into the engine's <see cref="ObstacleShape"/>.</summary>
internal static class GraphicsObstacleShape
{
    internal static ObstacleShape From(Mesh mesh)
    {
        List<Vector3> triangles = [], wood = [];
        Collect(mesh, Matrix4x4.Identity, triangles, wood);
        return new(triangles, wood);
    }

    /// <summary>Every mesh under a node, relative to the node's own transform.</summary>
    internal static ObstacleShape From(Node root)
    {
        List<Vector3> triangles = [], wood = [];
        if (Matrix4x4.Invert(root.WorldMatrix, out var toLocal))
            foreach (var part in root.Traverse())
                if (part.Mesh is { } mesh) Collect(mesh, part.WorldMatrix * toLocal, triangles, wood);
        return new(triangles, wood);
    }

    private static void Collect(Mesh mesh, Matrix4x4 matrix, List<Vector3> triangles, List<Vector3> wood)
    {
        foreach (var primitive in mesh.Primitives)
        {
            if (primitive.Topology is not (PrimitiveTopology.Triangles or PrimitiveTopology.TriangleStrip or PrimitiveTopology.TriangleFan)) continue;
            // Leaves give way to the player; what the wind does not bend like a leaf is wood.
            var rigid = primitive.Material is not { WindResponse: >= GraphicsFoliageWind.Leaves };
            foreach (var index in primitive.GetTriangleIndices())
            {
                var point = Vector3.Transform(primitive.Positions[index], matrix);
                triangles.Add(point);
                if (rigid) wood.Add(point);
            }
        }
    }
}
