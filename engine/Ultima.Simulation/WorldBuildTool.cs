using System.Text;
using System.Text.Json;

namespace Ultima.Terrain;

/// <summary>
/// The terrain editing tool: the selected mode and its settings, the first click of a passage and the points of a
/// tunnel. Each click on the ground becomes a world operation, as JSON without the client id (the renderer adds it and
/// sends it). Picking stays in the renderer; removing a placement and collecting do not go through this tool.
/// </summary>
internal sealed class WorldBuildTool
{
    internal const double DefaultRadius = 5, MinimumRadius = .5, MaximumRadius = 8;
    internal const double DefaultHeight = 1.2, MinimumHeight = .1, MaximumHeight = 2;
    /// <summary>A passage lowers the ground by this much, in metres.</summary>
    internal const double PassageDepth = -1.5;
    /// <summary>A cave starts this far below the clicked point and is this deep, in metres.</summary>
    internal const double CaveDrop = 3, CaveDepth = 3;
    internal const double MaximumCaveRadius = 6, MaximumTunnelRadius = 3;
    internal const int TunnelPoints = 3;

    private readonly List<(double X, double Y, double Z)> _tunnel = [];
    private (double X, double Z)? _passageStart;

    internal string Mode { get; private set; } = "off";
    internal string Asset { get; private set; } = "";
    internal double Radius { get; private set; } = DefaultRadius;
    internal double Height { get; private set; } = DefaultHeight;
    internal string Material { get; private set; } = "sand";

    /// <summary>
    /// Selects a mode and, when given, its settings: empty strings and zero or NaN numbers keep the current value,
    /// non-numeric radius or height fall back to the defaults. Returns true when the mode changed.
    /// </summary>
    internal bool Select(string mode, string asset, double radius, double height, string material)
    {
        var next = string.IsNullOrEmpty(mode) ? "off" : mode;
        var changed = next != Mode;
        if (changed) _tunnel.Clear();
        Mode = next;
        _passageStart = null;
        if (asset.Length > 0) Asset = asset;
        if (radius != 0) Radius = Math.Clamp(double.IsFinite(radius) ? radius : DefaultRadius, MinimumRadius, MaximumRadius);
        if (height != 0) Height = Math.Clamp(double.IsFinite(height) ? height : DefaultHeight, MinimumHeight, MaximumHeight);
        if (material.Length > 0) Material = material;
        return changed;
    }

    /// <summary>
    /// Selects from the page's request, JSON {mode, asset, r, dh, mat}: a missing mode turns the tool off and other
    /// missing values keep the current ones. Returns whether the mode changed, or null when the request is not an object.
    /// </summary>
    internal bool? Select(string json)
    {
        using var document = JsonDocument.Parse(json);
        var request = document.RootElement;
        if (request.ValueKind != JsonValueKind.Object) return null;
        string Text(string name) =>
            request.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() ?? "" : "";
        double Number(string name) =>
            request.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Number &&
            value.GetDouble() is var number && double.IsFinite(number) ? number : 0;
        return Select(Text("mode"), Text("asset"), Number("r"), Number("dh"), Text("mat"));
    }

    /// <summary>Forgets the tunnel points (the renderer removes its guide).</summary>
    internal void ClearTunnel() => _tunnel.Clear();

    /// <summary>
    /// Turns a click on the ground at (x, y, z) into the tool's answer, as JSON: <c>op</c> holds the world operation
    /// to send, <c>buildMode</c> the mode label to show and <c>guide</c> the tunnel points chosen so far.
    /// Returns an empty string when the click does nothing.
    /// </summary>
    internal string Click(double x, double y, double z)
    {
        using var stream = new MemoryStream();
        using (var json = new Utf8JsonWriter(stream))
        {
            json.WriteStartObject();
            if (!Write(json, x, y, z)) return "";
            json.WriteEndObject();
        }
        return Encoding.UTF8.GetString(stream.ToArray());
    }

    /// <summary>The tool settings as the renderer reports them (<c>game.build.state()</c>).</summary>
    internal string StateJson()
    {
        using var stream = new MemoryStream();
        using (var json = new Utf8JsonWriter(stream))
        {
            json.WriteStartObject();
            WriteState(json);
            json.WriteEndObject();
        }
        return Encoding.UTF8.GetString(stream.ToArray());
    }

    // Writes the same settings into an object the caller opened.
    internal void WriteState(Utf8JsonWriter json)
    {
        json.WriteString("mode", Mode);
        json.WriteString("asset", Asset);
        json.WriteNumber("r", Radius);
        json.WriteNumber("dh", Height);
        json.WriteString("mat", Material);
        if (_passageStart is { } start)
        {
            json.WriteStartObject("p1");
            json.WriteNumber("x", start.X);
            json.WriteNumber("z", start.Z);
            json.WriteEndObject();
        }
        else json.WriteNull("p1");
    }

    private bool Write(Utf8JsonWriter json, double x, double y, double z)
    {
        switch (Mode)
        {
            case "tunnel":
                _tunnel.Add((x, y, z));
                if (_tunnel.Count < TunnelPoints)
                {
                    json.WriteStartArray("guide");
                    foreach (var point in _tunnel) Point(json, point.X, point.Y, point.Z);
                    json.WriteEndArray();
                    return true;
                }
                Operation(json, "tunnel");
                json.WriteStartArray("points");
                foreach (var point in _tunnel) Point(json, point.X, point.Y, point.Z);
                json.WriteEndArray();
                json.WriteNumber("r", Math.Min(MaximumTunnelRadius, Radius));
                json.WriteEndObject();
                json.WriteStartArray("guide");
                json.WriteEndArray();
                _tunnel.Clear();
                return true;
            case "passage":
                if (_passageStart is not { } start)
                {
                    _passageStart = (Round(x), Round(z));
                    json.WriteString("buildMode", "passage-b");
                    return true;
                }
                Operation(json, "passage");
                json.WriteNumber("x1", start.X);
                json.WriteNumber("z1", start.Z);
                json.WriteNumber("x2", Round(x));
                json.WriteNumber("z2", Round(z));
                json.WriteNumber("r", Radius);
                json.WriteNumber("dh", PassageDepth);
                json.WriteEndObject();
                json.WriteString("buildMode", "passage");
                _passageStart = null;
                return true;
            case "raise" or "dig":
                Operation(json, "sculpt");
                Position(json, x, z);
                json.WriteNumber("r", Radius);
                json.WriteNumber("dh", Round(Mode == "raise" ? Height : -Height));
                json.WriteEndObject();
                return true;
            case "paint":
                Operation(json, "paint");
                Position(json, x, z);
                json.WriteNumber("r", Radius);
                json.WriteString("mat", Material);
                json.WriteEndObject();
                return true;
            case "cave":
                Operation(json, "carve");
                Position(json, x, z);
                json.WriteNumber("r", Math.Min(MaximumCaveRadius, Radius + 1));
                json.WriteNumber("y0", Round(y - CaveDrop));
                json.WriteNumber("depth", CaveDepth);
                json.WriteEndObject();
                return true;
            case "place" when Asset.Length > 0:
                Operation(json, "place");
                json.WriteString("asset", Asset);
                json.WriteNumber("x", Round(x));
                json.WriteNumber("y", Round(y));
                json.WriteNumber("z", Round(z));
                json.WriteNumber("rot", 0);
                json.WriteNumber("scale", 1);
                json.WriteEndObject();
                return true;
            default:
                return false;
        }
    }

    private static void Operation(Utf8JsonWriter json, string action)
    {
        json.WriteStartObject("op");
        json.WriteString("action", action);
    }

    private static void Position(Utf8JsonWriter json, double x, double z)
    {
        json.WriteNumber("x", Round(x));
        json.WriteNumber("z", Round(z));
    }

    private static void Point(Utf8JsonWriter json, double x, double y, double z)
    {
        json.WriteStartObject();
        json.WriteNumber("x", x);
        json.WriteNumber("y", y);
        json.WriteNumber("z", z);
        json.WriteEndObject();
    }

    // World edits are stored to the millimetre.
    // Rounds half up, as the JavaScript client did (Math.round).
    private static double Round(double value) => Math.Floor(value * 1000 + .5) / 1000;
}
