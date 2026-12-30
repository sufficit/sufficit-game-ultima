using System.Numerics;
using Sufficit.Graphics;
using Sufficit.Graphics.Assets;

namespace Ultima.Terrain.Graphics;

/// <summary>The shared acetate frame and clear lenses in Innerscene bind-pose metres, with +Z toward the face front.</summary>
internal static class GraphicsCastEyewear
{
    private static readonly Lazy<Mesh> Shared = new(Build);
    internal static Mesh Mesh => Shared.Value;

    private static Mesh Build()
    {
        var frame = new Material { Name = "cast-acetate", BaseColorFactor = new(.067f, .054f, .048f, 1),
            RoughnessFactor = .26f, MetallicFactor = 0 };
        var glass = new Material { Name = "cast-lens", BaseColorFactor = new(.7f, .86f, .94f, .16f),
            RoughnessFactor = .09f, MetallicFactor = 0, AlphaMode = AlphaMode.Blend, DoubleSided = true };
        var mesh = new Mesh { Name = "cast-eyewear" };
        mesh.Primitives.Add(Primitive(WorldEyewearShape.Lens(-1), glass));
        mesh.Primitives.Add(Primitive(WorldEyewearShape.Lens(1), glass));
        mesh.Primitives.Add(Primitive(WorldEyewearShape.Frame(), frame));
        return mesh;
    }

    private static MeshPrimitive Primitive((Vector3[] Points, uint[] Triangles) shape, Material material)
    {
        var primitive = new MeshPrimitive { Positions = shape.Points, Indices = shape.Triangles, Material = material };
        primitive.ComputeNormals();
        return primitive;
    }
}
