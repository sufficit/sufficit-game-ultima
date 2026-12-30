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

    internal static Node Create(string name)
    {
        var texture = new Texture
        {
            Name = name, Image = Image.FromPixels(WorldSkyPaint.Width, WorldSkyPaint.Height, WorldSkyPaint.Pixels(), name: name),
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
}
