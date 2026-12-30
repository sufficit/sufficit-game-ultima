using System.Globalization;
using System.Text.Encodings.Web;

namespace Ultima.Terrain;

/// <summary>
/// What the page is told about a collection: the resource and the point the player reached for, as JSON, and the
/// markers of the action that carry them. It uses no renderer type.
/// </summary>
internal static class WorldCollectTarget
{
    /// <summary>The target of an action that collects nothing.</summary>
    internal const string None = "null";

    /// <summary>Soil dug at an engine-space point; <paramref name="material"/> is the label of the ground there.</summary>
    internal static string Soil(string material, double x, double z) =>
        $"{{\"resource\":{{\"item\":\"{Escape(material)}\",\"kind\":\"soil\",\"x\":{Number(x)},\"z\":{Number(z)}}},{Point(x, z)}}}";

    /// <summary>A scattered or placed object, or painted water, which also tells the brush that painted it.</summary>
    internal static string Object(string id, string asset, double x, double z, (double X, double Z, double R)? brush = null)
    {
        var painted = brush is { } b ? $",\"brush\":{{\"x\":{Number(b.X)},\"z\":{Number(b.Z)},\"r\":{Number(b.R)}}}" : "";
        var item = Escape(WorldResourceLabels.Label(asset));
        return $"{{\"resource\":{{\"id\":\"{Escape(id)}\",\"item\":\"{item}\",\"kind\":\"object\"{painted}}},{Point(x, z)}}}";
    }

    /// <summary>The event of a marker the action crossed; <paramref name="target"/> is JSON written by this class.</summary>
    internal static string Marker(string name, string payload, string target) =>
        $"{{\"marker\":{{\"name\":\"{Escape(name)}\",\"payload\":\"{Escape(payload)}\",\"target\":{target}}}}}";

    private static string Point(double x, double z) => $"\"point\":{{\"x\":{Number(x)},\"z\":{Number(z)}}}";

    private static string Number(double value) => value.ToString("R", CultureInfo.InvariantCulture);

    private static string Escape(string text) => JavaScriptEncoder.Default.Encode(text);
}
