using Sufficit.Graphics;
using Sufficit.Graphics.Assets;
using Sufficit.Graphics.Geometry;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    // The sun and the moon as glowing spheres along the engine's sky directions, with the size, glow and distance the
    // engine gives (WorldSkyDisc). The renderer fogs them like any mesh; the moon turns its lit face to the sun (WorldMoonPhase).
    private Node? _sunDisc, _moonDisc, _skyDome;
    private double _skyLevel = -1;

    /// <summary>Whether the sun and the moon discs are showing, for the measurement probe.</summary>
    internal (bool Sun, bool Moon) SkyDiscs => (_sunDisc?.Visible == true, _moonDisc?.Visible == true);

    private static Node Disc(string name, WorldSkyDisc look)
    {
        var material = new Material { Name = name, BaseColorFactor = new(0, 0, 0, 1), EmissiveFactor = look.Glow, EmissiveStrength = look.Strength, MetallicFactor = 0, RoughnessFactor = 1 };
        return new Node(name) { Mesh = MeshBuilder.ToMesh(name, MeshBuilder.Sphere(look.Diameter / 2, 16, 10, material)), Visible = false };
    }

    // Each frame, after the camera: the discs keep their direction from the eye and show by the engine's levels.
    private void PlaceSky()
    {
        if (_renderer is null) return;
        _sunDisc ??= Scene.Add(Disc("sun-disc", WorldSkyDisc.Sun));
        _moonDisc ??= Scene.Add(GraphicsMoon.Create("moon", WorldSkyDisc.Moon.Diameter, WorldSkyDisc.Moon.Glow, WorldSkyDisc.Moon.Strength));
        _skyDome ??= Scene.Add(GraphicsSkyDome.Create("sky"));
        var eye = _renderer.Camera.Position;
        _skyDome.Translation = eye;
        if (_skyLevel != _light[WorldLighting.SkyLevel])
        {
            _skyLevel = _light[WorldLighting.SkyLevel];
            _skyDome.Mesh!.Primitives[0].Material!.BaseColorFactor = WorldSkyPaint.Tint(_skyLevel);
            // The first frame has no light yet.
            _skyDome.Visible = _skyLevel > 0;
        }
        const int sky = WorldLighting.Sky;
        var sun = ToGraphics(_light[sky], _light[sky + 1], _light[sky + 2]);
        _sunDisc.Translation = eye + sun * WorldSkyDisc.Distance;
        _moonDisc.Rotation = WorldMoonPhase.Facing(sun);
        _moonDisc.Translation = eye + ToGraphics(_light[sky + 3], _light[sky + 4], _light[sky + 5]) * WorldSkyDisc.Distance;
        _sunDisc.Visible = WorldSkyDisc.Shows(_light[WorldLighting.SunDisc]);
        _moonDisc.Visible = WorldSkyDisc.Shows(_light[WorldLighting.Moon]);
    }
}
