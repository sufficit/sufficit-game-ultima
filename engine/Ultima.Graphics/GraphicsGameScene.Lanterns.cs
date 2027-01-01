using System.Numerics;
using Sufficit.Graphics;
using Sufficit.Graphics.Assets;
using Sufficit.Graphics.Geometry;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    // Garden lanterns, built with the Babylon.js game's measurements: base, post, four-sided roof and a glass box that
    // shows lit or unlit, with a point light switched by the engine's rules (WorldLanterns).
    private readonly List<Lantern> _lanterns = [];
    private readonly Material _lanternMetal = new()
    {
        Name = "lantern-metal", BaseColorFactor = new(WorldLanternLook.Metal, 1),
        MetallicFactor = WorldLanternLook.Metallic, RoughnessFactor = WorldLanternLook.MetalRoughness,
    };
    private readonly Material _unlitGlass = new()
    {
        Name = "lantern-glass-unlit", BaseColorFactor = new(WorldLanternLook.UnlitGlass, 1),
        MetallicFactor = 0, RoughnessFactor = WorldLanternLook.UnlitRoughness,
    };

    // The garden's lantern lights carry WorldLanterns.SceneCandela per unit of the engine's intensity: 10 puts a
    // 2000 lm lantern (2.7) on a 3 m post at 27 cd. Sufficit.Graphics 1.0.132 falls with the square of the distance
    // inside the 7 m range window, so on ground of albedo 0.45 that light adds about 0.35 to the green channel at the
    // post's foot, 0.20 at 2 m and 0.014 at 5 m, under the 0.76 from which the renderer's tone mapper starts turning a
    // colour towards white, and the fog scatters a quarter of the haze it did from the former figure. That figure,
    // 40, was fitted to the mean luminance of the night frame with the default 13 lm lantern (lantern-parity): the
    // mean hid the peak, and the garden's 500 to 2000 lm lanterns saturated every surface within 2 to 3 m of their
    // posts, burned white at the foot of the short ones and washed the whole night green through the fog (2026-12-19
    // and 2026-12-21). ?lampScale= overrides it.
    internal float LampScale { get; set; } = (float)WorldLanterns.SceneCandela;

    // By day the light is LampScale times this. ?lampDayRatio= overrides it.
    internal float LampDayRatio { get; set; } = WorldLanternLook.DayRatio;

    /// <summary>Lanterns shining, for the measurement probe.</summary>
    internal int LitLanterns => _lanterns.Count(lantern => lantern.Light.Light!.Intensity > 0);

    // Draws a lantern with the engine's measurements; the engine stands it and holds its shape.
    private Node DrawLantern(WorldLantern lantern)
    {
        var (pole, color) = (lantern.Pole, lantern.Colour);
        var node = new Node("place");
        node.AddChild(Part("lantern-base", GraphicsShapes.Cylinder(WorldLanternShape.BaseHeight, WorldLanternShape.BaseRadius,
            WorldLanternShape.BaseRadius, WorldLanternShape.Sides, _lanternMetal), WorldLanternShape.BaseCenter));
        node.AddChild(Part("lantern-post", GraphicsShapes.Cylinder(pole, WorldLanternShape.PostRadius, WorldLanternShape.PostRadius,
            WorldLanternShape.Sides, _lanternMetal), WorldLanternShape.PostCenter(pole)));
        node.AddChild(Part("lantern-roof", GraphicsShapes.Cylinder(WorldLanternShape.RoofHeight, WorldLanternShape.RoofBottomRadius,
            WorldLanternShape.RoofTopRadius, WorldLanternShape.RoofSides, _lanternMetal), WorldLanternShape.RoofCenter(pole)));
        var litGlass = new Material
        {
            Name = "lantern-glass-" + lantern.Rgb, BaseColorFactor = new(color, 1), EmissiveFactor = color,
            EmissiveStrength = WorldLanternLook.GlowStrength, MetallicFactor = 0, RoughnessFactor = WorldLanternLook.LitRoughness,
        };
        var glass = new Vector3(WorldLanternShape.GlassWidth, WorldLanternShape.GlassHeight, WorldLanternShape.GlassWidth);
        var glassCenter = WorldLanternShape.GlassCenter(pole);
        var lit = node.AddChild(Part("lantern-glass-lit", MeshBuilder.Box(glass, litGlass), glassCenter));
        var unlit = node.AddChild(Part("lantern-glass-unlit", MeshBuilder.Box(glass, _unlitGlass), glassCenter));
        AddLanternLight(node, lantern, lit, unlit);
        return node;
    }

    // The light hangs where the engine says, in its colour; it stays off until the first frame.
    private void AddLanternLight(Node node, WorldLantern lantern, Node lit, Node unlit)
    {
        var light = node.AddChild(new Node("lantern-light")
        {
            Translation = new(0, lantern.LightHeight, 0),
            Light = new Light { Name = "garden-light", Kind = LightKind.Point, Color = lantern.Colour, Intensity = 0, Range = (float)WorldLampReceivers.Range },
        });
        _lanterns.Add(new Lantern(lantern, lit, unlit, light));
    }

    private static Node Part(string name, MeshPrimitive primitive, float height)
    {
        var mesh = new Mesh { Name = name };
        mesh.Primitives.Add(primitive);
        return new Node(name) { Mesh = mesh, Translation = new(0, height, 0) };
    }

    // Each frame: shows the light the engine decides for each lantern (WorldLantern).
    private void UpdateLanterns()
    {
        if (_lanterns.Count == 0) return;
        var avatars = _playerSession.AvatarPositions(_sim.X, _sim.Z);
        var daylight = _light[WorldLighting.Daylight];
        var allowed = Has(GraphicsFeatures.Lanterns);
        foreach (var lantern in _lanterns)
        {
            var state = lantern.State;
            state.Advance(allowed, LampScale, LampDayRatio, daylight, avatars);
            lantern.Lit.Visible = state.Shines;
            lantern.Unlit.Visible = !state.Shines;
            lantern.Light.Light!.Intensity = state.Candela;
        }
    }
}
