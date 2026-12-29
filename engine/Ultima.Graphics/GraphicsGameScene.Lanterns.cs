using System.Numerics;
using System.Text.Json;
using Sufficit.Graphics;
using Sufficit.Graphics.Assets;
using Sufficit.Graphics.Geometry;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    // Garden lanterns, built with the Babylon.js game's measurements: base, post, four-sided roof and a glass box that
    // shows lit or unlit, with a point light switched by the engine's rules (WorldLanterns).
    private readonly List<Lantern> _lanterns = [];
    private readonly Material _lanternMetal = new() { Name = "lantern-metal", BaseColorFactor = new(.16f, .13f, .09f, 1), MetallicFactor = .2f, RoughnessFactor = .7f };
    private readonly Material _unlitGlass = new() { Name = "lantern-glass-unlit", BaseColorFactor = new(.30f, .27f, .21f, 1), MetallicFactor = 0, RoughnessFactor = .4f };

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

    // By day the light is LampScale times this: 3 cd per unit of intensity keeps the 2000 lm lantern's pool (0.11 at
    // the foot of its post, 0.06 at 2 m) near the ground's share of the low winter sun (0.06) and under the summer
    // sun's (0.20), so by day the lanterns read as path lights and never outshine the sun. The night keeps the full
    // figure; the engine's daylight level blends the two. ?lampDayRatio= overrides it.
    internal float LampDayRatio { get; set; } = .3f;

    /// <summary>Lanterns shining, for the measurement probe.</summary>
    internal int LitLanterns => _lanterns.Count(lantern => lantern.Light.Light!.Intensity > 0);

    // Draws a lantern with the engine's measurements and gives the engine's shape for the same post.
    private (Node Node, ObstacleShape Shape) PlaceLantern(JsonElement p)
    {
        var parameters = p.TryGetProperty("parameters", out var values) ? values : default;
        double Parameter(string name) =>
            parameters.ValueKind == JsonValueKind.Object && parameters.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Number
                ? v.GetDouble() : double.NaN;
        Span<double> settings = stackalloc double[WorldLanterns.SettingsSize];
        WorldLanterns.Settings(Parameter("poleHeight"), Parameter("lightRgb"), Parameter("lightIntensity"), Parameter("lightLumens"),
            Parameter("activationDistance"), Parameter("lightEnabled"), settings);
        var pole = (float)settings[0];
        var rgb = (int)settings[1];
        var color = new Vector3(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f);
        var transform = WorldPlacementTransform.Resolve(Number(p, "scale"), Number(p, "rot"), Parameter("scaleX"), Parameter("scaleY"),
            Parameter("scaleZ"), double.NaN, double.NaN, Parameter("rotationY"), double.NaN);
        double x = Number(p, "x"), z = Number(p, "z"), y = Number(p, "y");
        var ground = double.IsFinite(y) && y != 0 ? y : GroundHeight(x, z);
        var node = new Node("place-" + Text(p, "uid"))
        {
            Translation = ToGraphics(x, ground - .02, z),
            Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitY, (float)-transform[3]),
            Scale = new((float)transform[0], (float)transform[1], (float)transform[2]),
        };
        node.AddChild(Part("lantern-base", GraphicsShapes.Cylinder(WorldLanternShape.BaseHeight, WorldLanternShape.BaseRadius,
            WorldLanternShape.BaseRadius, WorldLanternShape.Sides, _lanternMetal), WorldLanternShape.BaseCenter));
        node.AddChild(Part("lantern-post", GraphicsShapes.Cylinder(pole, WorldLanternShape.PostRadius, WorldLanternShape.PostRadius,
            WorldLanternShape.Sides, _lanternMetal), WorldLanternShape.PostCenter(pole)));
        node.AddChild(Part("lantern-roof", GraphicsShapes.Cylinder(WorldLanternShape.RoofHeight, WorldLanternShape.RoofBottomRadius,
            WorldLanternShape.RoofTopRadius, WorldLanternShape.RoofSides, _lanternMetal), WorldLanternShape.RoofCenter(pole)));
        var litGlass = new Material
        {
            Name = "lantern-glass-" + rgb, BaseColorFactor = new(color, 1), EmissiveFactor = color, EmissiveStrength = 2, MetallicFactor = 0,
            RoughnessFactor = .3f,
        };
        var glass = new Vector3(WorldLanternShape.GlassWidth, WorldLanternShape.GlassHeight, WorldLanternShape.GlassWidth);
        var glassCenter = WorldLanternShape.GlassCenter(pole);
        var lit = node.AddChild(Part("lantern-glass-lit", MeshBuilder.Box(glass, litGlass), glassCenter));
        var unlit = node.AddChild(Part("lantern-glass-unlit", MeshBuilder.Box(glass, _unlitGlass), glassCenter));
        var light = node.AddChild(new Node("lantern-light")
        {
            Translation = new(0, glassCenter, 0),
            Light = new Light { Name = "garden-light", Kind = LightKind.Point, Color = color, Intensity = 0, Range = (float)WorldLampReceivers.Range },
        });
        _lanterns.Add(new Lantern(settings.ToArray(), x, z, lit, unlit, light));
        return (node, WorldLanternShape.Create(pole));
    }

    private static Node Part(string name, MeshPrimitive primitive, float height)
    {
        var mesh = new Mesh { Name = name };
        mesh.Primitives.Add(primitive);
        return new Node(name) { Mesh = mesh, Translation = new(0, height, 0) };
    }

    // Each frame: a lantern shines when enabled, with output and, with a sensor, an avatar within its activation distance.
    private void UpdateLanterns()
    {
        if (_lanterns.Count == 0) return;
        var avatars = AvatarPositions();
        var daylight = _light[WorldLighting.Daylight];
        foreach (var lantern in _lanterns)
        {
            var s = lantern.Settings;
            var active = Has(GraphicsFeatures.Lanterns) && WorldLanterns.Active(s[5], s[3], s[2], s[4], lantern.X, lantern.Z, avatars);
            var scale = (float)WorldLanterns.Scale(LampScale, LampScale * LampDayRatio, daylight, s[0] + .17);
            lantern.Lit.Visible = active;
            lantern.Unlit.Visible = !active;
            lantern.Light.Light!.Intensity = active ? (float)WorldLanterns.Intensity(s[3], s[2]) * scale : 0;
        }
    }
}
