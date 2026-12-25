using System.Numerics;
using Sufficit.Graphics;
using Sufficit.Graphics.Assets;
using Sufficit.Graphics.Geometry;

namespace Ultima.Terrain.Graphics;

/// <summary>
/// The sky of the Babylon.js game: a gradient from the zenith down with translucent clouds near the horizon, on a sphere
/// around the camera. The mesh and the texture never change; the light of the hour and of the weather is the base colour.
/// </summary>
internal static class GraphicsSkyDome
{
    // The distance the renderer marches its fog to for the bare background, and past the last loaded ground.
    internal const float Radius = 150;
    internal const int Width = 64, Height = 512, Clouds = 46;

    private static readonly (float At, Vector3 Color)[] Stops =
        [(0, new(49, 97, 158)), (.45f, new(122, 163, 204)), (.72f, new(182, 201, 220)), (1, new(213, 223, 232))];

    internal static Node Create(string name)
    {
        var texture = new Texture
        {
            Name = name, Image = Image.FromPixels(Width, Height, Pixels(), name: name),
            Sampler = new Sampler { WrapS = TextureWrap.Repeat, WrapT = TextureWrap.ClampToEdge },
        };
        // Seen from inside, unlit and never wet.
        var material = new Material
        {
            Name = name, BaseColorTexture = new TextureReference { Texture = texture }, Unlit = true, DoubleSided = true,
            MetallicFactor = 0, RoughnessFactor = 1, Porosity = 0,
        };
        return new Node(name)
        {
            Mesh = MeshBuilder.ToMesh(name, MeshBuilder.Sphere(Radius, 24, 16, material)),
            // An empty shadow mesh casts nothing: the dome would shade the whole garden.
            ShadowMesh = new Mesh { Name = name + ":shadow" }, Visible = false,
        };
    }

    /// <summary>Linear base colour of a sky level, which the Babylon.js game multiplies in display space.</summary>
    internal static Vector4 Tint(double level)
    {
        var linear = (float)Math.Pow(Math.Clamp(level, 0, 1), 2.2);
        return new(linear, linear, linear, 1);
    }

    /// <summary>Display colour (0 to 255) of the clear gradient, from the zenith (0) to the nadir (1).</summary>
    internal static Vector3 Gradient(float at)
    {
        for (var i = 1; i < Stops.Length; i++)
            if (at <= Stops[i].At)
                return Vector3.Lerp(Stops[i - 1].Color, Stops[i].Color, (at - Stops[i - 1].At) / (Stops[i].At - Stops[i - 1].At));
        return Stops[^1].Color;
    }

    // Row 0 is the zenith. The clouds are the same on every visit and wrap around, so the sphere shows no seam.
    internal static byte[] Pixels()
    {
        var colors = new Vector3[Width * Height];
        for (var y = 0; y < Height; y++) Array.Fill(colors, Gradient((y + .5f) / Height), y * Width, Width);
        var random = new Random(46);
        for (var i = 0; i < Clouds; i++)
        {
            float cx = random.NextSingle() * Width, cy = 60 + random.NextSingle() * 230;
            float rx = 5 + random.NextSingle() * 13, ry = rx * .42f, alpha = .10f + random.NextSingle() * .22f;
            for (var y = (int)(cy - ry); y <= (int)(cy + ry) + 1; y++)
                for (var x = 0; x < Width; x++)
                {
                    var dx = Math.Abs(x + .5f - cx);
                    dx = Math.Min(dx, Width - dx) / rx;
                    var dy = (y + .5f - cy) / ry;
                    // Solid to two thirds of the ellipse, then soft to its edge.
                    var cover = Math.Clamp((1 - MathF.Sqrt(dx * dx + dy * dy)) * 3, 0, 1);
                    ref var color = ref colors[y * Width + x];
                    color = Vector3.Lerp(color, new(255), alpha * cover);
                }
        }
        var pixels = new byte[colors.Length * 4];
        for (var i = 0; i < colors.Length; i++)
        {
            var color = colors[i];
            (pixels[i * 4], pixels[i * 4 + 1], pixels[i * 4 + 2], pixels[i * 4 + 3]) =
                ((byte)MathF.Round(color.X), (byte)MathF.Round(color.Y), (byte)MathF.Round(color.Z), 255);
        }
        return pixels;
    }
}
