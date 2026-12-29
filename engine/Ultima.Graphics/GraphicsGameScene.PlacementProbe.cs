using System.Globalization;
using System.Numerics;
using System.Text.Json;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    /// <summary>
    /// What the scene draws for one placement (its uid): visibility, scale, yaw, height in metres, the base colours of
    /// its materials and, for a lantern, its light: height above the placement, colour and output in the engine's
    /// units (WorldLanterns.Intensity). "null" when the scene has no such placement.
    /// </summary>
    private string PlacementProbe(JsonElement args)
    {
        static string N(double value) => double.IsFinite(value) ? value.ToString("R", CultureInfo.InvariantCulture) : "null";
        static string V(float x, float y, float z) => $"[{N(x)},{N(y)},{N(z)}]";
        if (args.ValueKind != JsonValueKind.Array || args.GetArrayLength() == 0 || args[0].ValueKind != JsonValueKind.String ||
            !_placements.TryGetValue(args[0].GetString()!, out var node)) return "null";

        float low = float.PositiveInfinity, high = float.NegativeInfinity;
        var colors = new List<string>();
        foreach (var part in node.Traverse())
        {
            if (part.Mesh is null) continue;
            var world = part.WorldMatrix;
            foreach (var primitive in part.Mesh.Primitives)
            {
                if (primitive.Material is { } material)
                    colors.Add(V(material.BaseColorFactor.X, material.BaseColorFactor.Y, material.BaseColorFactor.Z));
                foreach (var position in primitive.Positions ?? [])
                {
                    var y = Vector3.Transform(position, world).Y;
                    low = Math.Min(low, y);
                    high = Math.Max(high, y);
                }
            }
        }

        var light = "null";
        foreach (var lantern in _lanterns)
        {
            if (lantern.Light.Parent != node) continue;
            var source = lantern.Light.Light!;
            var scale = WorldLanterns.Scale(LampScale, LampScale * LampDayRatio, _light[WorldLighting.Daylight], lantern.Settings[0] + .17);
            light = $"{{\"height\":{N(lantern.Light.WorldMatrix.Translation.Y - node.WorldMatrix.Translation.Y)}," +
                $"\"output\":{N(source.Intensity / scale)},\"color\":{V(source.Color.X, source.Color.Y, source.Color.Z)}}}";
        }
        var yaw = -2 * Math.Atan2(node.Rotation.Y, node.Rotation.W);
        return $"{{\"visible\":{(node.Visible ? "true" : "false")},\"scale\":{V(node.Scale.X, node.Scale.Y, node.Scale.Z)}," +
            $"\"yaw\":{N(yaw)},\"height\":{N(high - low)},\"colors\":[{string.Join(',', colors)}],\"light\":{light}}}";
    }
}
