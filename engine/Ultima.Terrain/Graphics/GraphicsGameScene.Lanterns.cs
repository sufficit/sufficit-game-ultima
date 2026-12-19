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

    // Babylon.js point lights on standard materials fade linearly to their range, while this renderer's fall with the
    // square of the distance, so no factor matches at every distance. Measured with the lantern-parity scenario after
    // the light-parity fit: a lit lantern adds 0.043 to the night frame in Babylon.js and 0.012, 0.024 and 0.033 here
    // at 10, 25 and 40; 40 gives a comparable pool without clipping near the post. ?lampScale= overrides it (the night
    // figure; LampDayRatio below scales it by day).
    internal float LampScale { get; set; } = 40;

    // By day the light is LampScale times this: by the formulas above, 40 made a 2000 lm lantern's pool 3.5 to 6.3
    // times the sun at its zenith on ground facing the light within 2 m of the post; 0.2 (8) puts 1.3 times that sun
    // at the post's foot and 0.7 of it at 2 m, against 0.9 and 0.7 in Babylon.js under the linear falloff assumed
    // above, and blends in between. A shorter post gets less, in proportion to the square of its height
    // (WorldLanterns.Scale).
    internal float LampDayRatio { get; set; } = .2f;

    /// <summary>Lanterns shining, for the measurement probe.</summary>
    internal int LitLanterns => _lanterns.Count(lantern => lantern.Light.Light!.Intensity > 0);

    private Node PlaceLantern(JsonElement p)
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
        var ground = double.IsFinite(y) && y != 0 ? y : BrowserExports.Height(x, z);
        var node = new Node("place-" + Text(p, "uid"))
        {
            Translation = ToGraphics(x, ground - .02, z),
            Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitY, (float)-transform[3]),
            Scale = new((float)transform[0], (float)transform[1], (float)transform[2]),
        };
        node.AddChild(Part("lantern-base", GraphicsShapes.Cylinder(.14f, .17f, .17f, 8, _lanternMetal), .07f));
        node.AddChild(Part("lantern-post", GraphicsShapes.Cylinder(pole, .05f, .05f, 8, _lanternMetal), .07f + pole / 2));
        node.AddChild(Part("lantern-roof", GraphicsShapes.Cylinder(.13f, .21f, .05f, 4, _lanternMetal), pole + .39f));
        var litGlass = new Material
        {
            Name = "lantern-glass-" + rgb, BaseColorFactor = new(color, 1), EmissiveFactor = color, EmissiveStrength = 2, MetallicFactor = 0,
            RoughnessFactor = .3f,
        };
        var lit = node.AddChild(Part("lantern-glass-lit", MeshBuilder.Box(new Vector3(.26f, .32f, .26f), litGlass), pole + .17f));
        var unlit = node.AddChild(Part("lantern-glass-unlit", MeshBuilder.Box(new Vector3(.26f, .32f, .26f), _unlitGlass), pole + .17f));
        var light = node.AddChild(new Node("lantern-light")
        {
            Translation = new(0, pole + .17f, 0),
            Light = new Light { Name = "garden-light", Kind = LightKind.Point, Color = color, Intensity = 0, Range = (float)WorldLampReceivers.Range },
        });
        _lanterns.Add(new Lantern(settings.ToArray(), x, z, lit, unlit, light));
        return node;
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
            var active = WorldLanterns.Active(s[5], s[3], s[2], s[4], lantern.X, lantern.Z, avatars);
            var scale = (float)WorldLanterns.Scale(LampScale, LampScale * LampDayRatio, daylight, s[0] + .17);
            lantern.Lit.Visible = active;
            lantern.Unlit.Visible = !active;
            lantern.Light.Light!.Intensity = active ? (float)WorldLanterns.Intensity(s[3], s[2]) * scale : 0;
        }
    }
}
