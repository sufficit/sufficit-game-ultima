using System.Numerics;
using Sufficit.Graphics;
using Sufficit.Graphics.Assets;
using Sufficit.Graphics.Geometry;

namespace Ultima.Terrain.Graphics;

/// <summary>
/// The moon with its phase: a sphere that glows by the cosine to its own pole, so turning the pole to the sun lights the
/// face the sun reaches, as the Babylon.js game does with a light of the moon alone. The mesh and the texture never change.
/// </summary>
internal static class GraphicsMoon
{
    internal static Node Create(string name, float diameter, Vector3 glow, float strength)
    {
        var texture = new Texture
        {
            Name = "moon-phase", Image = Image.FromPixels(1, WorldMoonPhase.Shades, WorldMoonPhase.Pixels(), name: "moon-phase"),
            Sampler = new Sampler { WrapS = TextureWrap.ClampToEdge, WrapT = TextureWrap.ClampToEdge },
        };
        var material = new Material
        {
            Name = name, BaseColorFactor = new(0, 0, 0, 1), EmissiveFactor = glow, EmissiveStrength = strength,
            EmissiveTexture = new TextureReference { Texture = texture }, MetallicFactor = 0, RoughnessFactor = 1,
        };
        return new Node(name) { Mesh = MeshBuilder.ToMesh(name, MeshBuilder.Sphere(diameter / 2, 16, 16, material)), Visible = false };
    }
}
