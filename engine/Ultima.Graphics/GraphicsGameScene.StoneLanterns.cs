using System.Text.Json;
using System.Numerics;
using Sufficit.Graphics;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    // The stone lantern is a catalog model with a glowing flame; this adds the light that flame gives.
    private const string StoneLanternAsset = "prop.stone-lantern";

    private void LightStoneLantern(Node node, JsonElement p)
    {
        var light = node.AddChild(new Node("lantern-light")
        {
            Translation = new(0, WorldLantern.StoneFlameHeight, 0),
            Light = new Light { Name = "garden-light", Kind = LightKind.Point, Color = new Vector3(1, .72f, .4f), Intensity = 0, Range = (float)WorldLampReceivers.Range },
        });
        var lit = node.AddChild(new Node("lantern-lit"));
        var unlit = node.AddChild(new Node("lantern-unlit"));
        _lanterns.Add(new Lantern(WorldLantern.Stone(Number(p, "x"), Number(p, "z")), lit, unlit, light));
    }
}
