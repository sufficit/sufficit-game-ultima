using System.Text.Json;
using System.Numerics;
using Sufficit.Graphics;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    // The stone lantern is a catalog model with a glowing flame; this adds the light that flame gives.
    private const string StoneLanternAsset = "prop.stone-lantern";
    // Height of the flame in the model, and a warm light of ordinary garden strength.
    private const float StoneFlameHeight = 1.13f;
    private const double StoneLumens = 2200, StoneRgb = 0xffb866;

    private void LightStoneLantern(Node node, JsonElement p)
    {
        Span<double> settings = stackalloc double[WorldLanterns.SettingsSize];
        // UpdateLanterns takes the light 17 cm above the pole height.
        WorldLanterns.Settings(StoneFlameHeight - .17, StoneRgb, double.NaN, StoneLumens, double.NaN, double.NaN, settings);
        var light = node.AddChild(new Node("lantern-light")
        {
            Translation = new(0, StoneFlameHeight, 0),
            Light = new Light { Name = "garden-light", Kind = LightKind.Point, Color = new Vector3(1, .72f, .4f), Intensity = 0, Range = (float)WorldLampReceivers.Range },
        });
        var lit = node.AddChild(new Node("lantern-lit"));
        var unlit = node.AddChild(new Node("lantern-unlit"));
        _lanterns.Add(new Lantern(settings.ToArray(), Number(p, "x"), Number(p, "z"), lit, unlit, light));
    }
}
