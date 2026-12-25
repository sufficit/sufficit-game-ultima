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
    internal const int Shades = 64;
    // What the dark side keeps, about the emissive of the Babylon.js moon over its colour.
    internal const float Earthshine = .02f;

    internal static Node Create(string name, float diameter, Vector3 glow, float strength)
    {
        var texture = new Texture
        {
            Name = "moon-phase", Image = Image.FromPixels(1, Shades, Pixels(), name: "moon-phase"),
            Sampler = new Sampler { WrapS = TextureWrap.ClampToEdge, WrapT = TextureWrap.ClampToEdge },
        };
        var material = new Material
        {
            Name = name, BaseColorFactor = new(0, 0, 0, 1), EmissiveFactor = glow, EmissiveStrength = strength,
            EmissiveTexture = new TextureReference { Texture = texture }, MetallicFactor = 0, RoughnessFactor = 1,
        };
        return new Node(name) { Mesh = MeshBuilder.ToMesh(name, MeshBuilder.Sphere(diameter / 2, 16, 16, material)), Visible = false };
    }

    /// <summary>Linear light of the surface whose normal makes this cosine with the sun.</summary>
    internal static float Light(float cosine) => Earthshine + (1 - Earthshine) * Math.Max(0, cosine);

    /// <summary>The rotation that turns the lit pole (+Y) to the sun, a unit direction.</summary>
    internal static Quaternion Facing(Vector3 sun)
    {
        // Half-way quaternion; straight down has no single axis, so any horizontal one serves.
        if (sun.Y < -.99999f) return Quaternion.CreateFromAxisAngle(Vector3.UnitX, MathF.PI);
        var axis = Vector3.Cross(Vector3.UnitY, sun);
        return Quaternion.Normalize(new(axis, 1 + sun.Y));
    }

    // One texel per band from the lit pole (V 0) to the dark one, sRGB encoded as emissive textures are.
    internal static byte[] Pixels()
    {
        var pixels = new byte[Shades * 4];
        for (var i = 0; i < Shades; i++)
        {
            var light = Light(MathF.Cos(MathF.PI * (i + .5f) / Shades));
            var encoded = light <= .0031308f ? light * 12.92f : 1.055f * MathF.Pow(light, 1 / 2.4f) - .055f;
            var value = (byte)Math.Clamp(MathF.Round(encoded * 255), 0, 255);
            (pixels[i * 4], pixels[i * 4 + 1], pixels[i * 4 + 2], pixels[i * 4 + 3]) = (value, value, value, 255);
        }
        return pixels;
    }
}
