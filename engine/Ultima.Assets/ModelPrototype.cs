using System.Numerics;
using Sufficit.Graphics;

namespace Ultima.Terrain.Graphics;

/// <summary>A model at the size it has in the world, standing on its origin, and how far it reaches on the ground.</summary>
internal static class ModelPrototype
{
    // One mesh in prototype space: every node's geometry moved by its world matrix, the WorldAssetCanon normalization
    // and the half turn that converts the glTF content (see Place). Materials are shared with the source.
    internal static Mesh Bake(Scene source, double size, string name)
    {
        var bounds = source.ComputeBounds();
        var canon = WorldAssetCanon.Normalize(size, bounds.Min.X, bounds.Min.Y, bounds.Min.Z, bounds.Max.X, bounds.Max.Y, bounds.Max.Z);
        var toPrototype = Matrix4x4.CreateScale((float)canon[0]) *
            Matrix4x4.CreateTranslation((float)canon[1], (float)canon[2], (float)canon[3]) * Matrix4x4.CreateRotationY(MathF.PI);
        var mesh = new Mesh { Name = name };
        foreach (var node in source.Traverse())
        {
            if (node.Mesh is null) continue;
            var matrix = node.WorldMatrix * toPrototype;
            Matrix4x4.Invert(matrix, out var inverse);
            var normalMatrix = Matrix4x4.Transpose(inverse);
            foreach (var primitive in node.Mesh.Primitives)
            {
                var baked = new MeshPrimitive
                {
                    Topology = primitive.Topology,
                    Positions = Array.ConvertAll(primitive.Positions, p => Vector3.Transform(p, matrix)),
                    Normals = primitive.Normals is { } normals
                        ? Array.ConvertAll(normals, n => Vector3.Normalize(Vector3.TransformNormal(n, normalMatrix))) : null,
                    Tangents = primitive.Tangents is { } tangents
                        ? Array.ConvertAll(tangents, t => new Vector4(Vector3.Normalize(Vector3.TransformNormal(new(t.X, t.Y, t.Z), matrix)), t.W)) : null,
                    Colors = primitive.Colors,
                    Indices = primitive.Indices,
                    Material = primitive.Material,
                };
                baked.TexCoords.AddRange(primitive.TexCoords);
                mesh.Primitives.Add(baked);
            }
        }
        return mesh;
    }

    // Wide or lying objects would be buried on a slope if their whole length counted.
    private const float LargestFoot = .25f;

    /// <summary>
    /// How far a prototype reaches from its origin where it touches the ground (its lowest twentieth), up to 25 cm.
    /// </summary>
    internal static double FootOf(Mesh mesh)
    {
        float bottom = float.PositiveInfinity, top = float.NegativeInfinity, foot = 0;
        foreach (var primitive in mesh.Primitives)
            foreach (var point in primitive.Positions) (bottom, top) = (Math.Min(bottom, point.Y), Math.Max(top, point.Y));
        var limit = bottom + (top - bottom) * .05f;
        foreach (var primitive in mesh.Primitives)
            foreach (var point in primitive.Positions)
                if (point.Y <= limit) foot = Math.Max(foot, new Vector2(point.X, point.Z).Length());
        return Math.Min(foot, LargestFoot);
    }
}
