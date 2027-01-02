using Sufficit.Graphics;
using Sufficit.Graphics.Assets;
using Sufficit.Graphics.Geometry;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    // The sun and the moon as glowing spheres with the size and glow the engine gives (WorldSkyDisc), where it places
    // them (WorldSkyPlaces). The renderer fogs them like any mesh.
    private Node? _sunDisc, _moonDisc, _skyDome;
    private readonly WorldSkyPlaces _skyPlaces = new();

    /// <summary>Whether the sun and the moon discs are showing, for the measurement probe.</summary>
    internal (bool Sun, bool Moon) SkyDiscs => (_skyPlaces.SunShows, _skyPlaces.MoonShows);

    private static Node Disc(string name, WorldSkyDisc look)
    {
        var material = new Material { Name = name, BaseColorFactor = new(0, 0, 0, 1), EmissiveFactor = look.Glow, EmissiveStrength = look.Strength, MetallicFactor = 0, RoughnessFactor = 1 };
        return new Node(name) { Mesh = MeshBuilder.ToMesh(name, MeshBuilder.Sphere(look.Diameter / 2, 16, 10, material)), Visible = false };
    }

    // Each frame, after the camera: the engine says where the sky's parts stand around the eye and which ones show.
    private void PlaceSky()
    {
        if (_renderer is null) return;
        _sunDisc ??= Scene.Add(Disc("sun-disc", WorldSkyDisc.Sun));
        _moonDisc ??= Scene.Add(GraphicsMoon.Create("moon", WorldSkyDisc.Moon.Diameter, WorldSkyDisc.Moon.Glow, WorldSkyDisc.Moon.Strength));
        _skyDome ??= Scene.Add(GraphicsSkyDome.Create("sky"));
        var eye = _renderer.Camera.Position;
        _skyDome.Translation = eye;
        if (_skyPlaces.Place(_light, eye))
        {
            _skyDome.Mesh!.Primitives[0].Material!.BaseColorFactor = _skyPlaces.Tint;
            _skyDome.Visible = _skyPlaces.PaintShows;
        }
        _sunDisc.Translation = _skyPlaces.Sun;
        _moonDisc.Rotation = _skyPlaces.MoonFacing;
        _moonDisc.Translation = _skyPlaces.Moon;
        _sunDisc.Visible = _skyPlaces.SunShows;
        _moonDisc.Visible = _skyPlaces.MoonShows;
    }
}
