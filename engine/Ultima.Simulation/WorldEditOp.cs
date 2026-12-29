using System.Globalization;
using System.Text.Json;

namespace Ultima.Terrain;

// One surface edit from the world journal: a sculpt (height change), a paint (ground material), a carve (cave floor
// and roof) or a tunnel (a swept volume through points). Json keeps the server's object for the renderer.
internal sealed record WorldEditOp(string Kind, double X, double Z, double R, double Dh, string? Material, double Y0, double Y1,
    double Radius, double[] Points, string? Revision, string Json)
{
    // The scattered scenery under this edit is hidden, as inside a carve.
    internal bool Clears { get; init; }

    internal bool ChangesGeometry => Kind != "paint";

    // Parses a server op; returns null for anything that is not a surface edit (placements, unknown kinds, tunnels
    // with fewer than two points).
    internal static WorldEditOp? Parse(JsonElement op)
    {
        if (op.ValueKind != JsonValueKind.Object || !op.TryGetProperty("kind", out var kindValue) ||
            kindValue.ValueKind != JsonValueKind.String) return null;
        var kind = kindValue.GetString()!;
        if (kind is not ("sculpt" or "paint" or "carve" or "tunnel")) return null;
        double[] points = [];
        if (kind == "tunnel")
        {
            if (!op.TryGetProperty("points", out var list) || list.ValueKind != JsonValueKind.Array || list.GetArrayLength() < 2)
                return null;
            points = new double[list.GetArrayLength() * 3];
            var i = 0;
            foreach (var point in list.EnumerateArray())
            {
                points[i++] = Number(point, "x");
                points[i++] = Number(point, "y");
                points[i++] = Number(point, "z");
            }
        }
        var material = op.TryGetProperty("mat", out var mat) && mat.ValueKind == JsonValueKind.String ? mat.GetString() : null;
        string? revision = op.TryGetProperty("rev", out var rev) && rev.ValueKind is not (JsonValueKind.Null or JsonValueKind.Undefined)
            ? rev.ValueKind == JsonValueKind.String ? rev.GetString() : rev.GetRawText()
            : null;
        return new(kind, Number(op, "x"), Number(op, "z"), Number(op, "r"), Number(op, "dh"), material, Number(op, "y0"),
            Number(op, "y1"), Number(op, "radius"), points, revision, op.GetRawText())
            { Clears = op.TryGetProperty("clear", out var clear) && clear.ValueKind == JsonValueKind.True };
    }

    // Resource id shared with the browser (surfaceResourceId): kind and revision, or kind and "x,z,r".
    internal string ResourceId(string kind) =>
        kind + ":" + (Revision ?? string.Join(',', JsNumber(X), JsNumber(Z), JsNumber(R)));

    // Number formatting as JavaScript String(number) for the values the journal carries.
    internal static string JsNumber(double value) =>
        double.IsNaN(value) ? "NaN" : value.ToString("R", CultureInfo.InvariantCulture);

    private static double Number(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Number ? value.GetDouble() : double.NaN;
}
