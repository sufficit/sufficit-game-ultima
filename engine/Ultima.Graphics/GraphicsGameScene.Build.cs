using System.Globalization;
using System.Text.Json;
using Sufficit.Graphics;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    // The terrain and object tools on this scene: the engine keeps the tool (WorldBuildTool), a click casts a ray
    // from the camera, and the answer is the world command the page sends to the server, as in the Babylon.js game.
    // In collect mode the click digs the soil under the pointer (GraphicsGameScene.Actions).
    private int _clicks;

    /// <summary>What the last click in collect mode met, for the measurement probe.</summary>
    internal string LastClick { get; private set; } = "";

    /// <summary>The tool mode the engine holds, for the measurement probe.</summary>
    internal string BuildMode => _world.BuildTool.Mode;

    /// <summary>Selects the tool; JSON {mode, asset, r, dh, mat}, where missing values keep the current ones.</summary>
    internal void SetBuildMode(string json)
    {
        using var document = JsonDocument.Parse(json);
        var options = document.RootElement;
        if (options.ValueKind != JsonValueKind.Object) return;
        double Value(string name) => Number(options, name) is var n && double.IsFinite(n) ? n : 0;
        var changed = _world.BuildTool.Select(Text(options, "mode") is { Length: > 0 } mode ? mode : "off", Text(options, "asset") ?? "",
            Value("r"), Value("dh"), Text(options, "mat") ?? "");
        if (changed) ClearTunnelGuide();
        if (_world.BuildTool.Mode != "collect") ClearPreview();
    }

    /// <summary>
    /// A click on the view (x and y from 0 to 1, left to right and top to bottom). Returns the world command as JSON
    /// ({"action": …, "cid": …}), or an empty string when the tool is off or the click hits nothing it can use.
    /// </summary>
    internal string Click(double x, double y, double aspect)
    {
        var mode = _world.BuildTool.Mode;
        if (_renderer is null) return "";
        var ray = _renderer.Camera.ScreenRay((float)x, (float)y, (float)aspect);
        if (mode == "off")
        {
            PointCarry(ray);
            return "";
        }
        var cid = "c" + (++_clicks).ToString(CultureInfo.InvariantCulture) + Random.Shared.Next(0x10000).ToString("x4", CultureInfo.InvariantCulture);
        if (mode == "remove")
        {
            // The node under the pointer belongs to a placement when one of its ancestors is the placement's root.
            var placed = Scene.Raycast(ray, 400, node => PlacementUid(node) is not null);
            return placed is { } hit && PlacementUid(hit.Node) is { } uid
                ? $"{{\"action\":\"remove\",\"uid\":\"{System.Text.Encodings.Web.JavaScriptEncoder.Default.Encode(uid)}\",\"cid\":\"{cid}\"}}"
                : "";
        }
        if (mode == "collect")
        {
            // The nearest of the ground and the scattered objects under the pointer.
            var target = PickGarden(ray, water: true);
            if (target is not { } hit)
            {
                LastClick = "collect: nothing under the pointer";
                return "";
            }
            LastClick = $"collect: {hit.Node.Name} at {hit.Point.X:0.##},{hit.Point.Y:0.##},{-hit.Point.Z:0.##} busy={_action is not null} frozen={_sim.Frozen}";
            if (ScatterOf(hit.Node) is { } set && hit.Instance >= 0) CollectObject(set.ResourceId(hit.Instance), set.Asset, hit.Point.X, hit.Point.Y, -hit.Point.Z);
            else if (PlacementUid(hit.Node) is { } placed && _placementAssets.TryGetValue(placed, out var asset))
                CollectObject("placed:" + placed, asset, hit.Point.X, hit.Point.Y, -hit.Point.Z);
            else if (_waterOps.TryGetValue(hit.Node, out var water))
                CollectObject(water.ResourceId("water"), "material.water", hit.Point.X, hit.Point.Y, -hit.Point.Z, water);
            else CollectSoil(hit.Point.X, hit.Point.Y, -hit.Point.Z);
            return "";
        }
        var ground = Scene.Raycast(ray, 400, node => _chunks.ContainsValue(node));
        if (ground is not { } point) return "";
        var answer = _world.BuildTool.Click(point.Point.X, point.Point.Y, -point.Point.Z);
        if (answer.Length == 0) return "";
        using var document = JsonDocument.Parse(answer);
        if (document.RootElement.TryGetProperty("guide", out var guide)) DrawTunnelGuide(guide);
        if (!document.RootElement.TryGetProperty("op", out var op) || op.ValueKind != JsonValueKind.Object) return "";
        // The engine's op gains the client id the page uses to match the server's answer.
        var text = op.GetRawText().TrimEnd();
        return text[..^1] + $",\"cid\":\"{cid}\"}}";
    }

    private GraphicsScatterSet? ScatterOf(Node node) =>
        node.Instances is { } instances ? _garden.Scatters.All.FirstOrDefault(set => ReferenceEquals(set.Current, instances)) : null;

    private static string? PlacementUid(Node? node)
    {
        for (; node is not null; node = node.Parent)
            if (node.Name?.StartsWith("place-", StringComparison.Ordinal) == true) return node.Name[6..];
        return null;
    }
}
