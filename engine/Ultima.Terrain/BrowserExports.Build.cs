using System.Runtime.InteropServices.JavaScript;
using System.Text;
using System.Text.Json;

namespace Ultima.Terrain;

internal static partial class BrowserExports
{
    private static readonly WorldBuildTool BuildTool = new();

    /// <summary>
    /// Selects the terrain tool mode and, when given, its settings (empty strings and zero keep the current value).
    /// Returns true when the mode changed, so the renderer clears the tunnel guide.
    /// </summary>
    [JSExport]
    internal static bool SelectBuildMode(string mode, string asset, double radius, double height, string material) =>
        BuildTool.Select(mode, asset, radius, height, material);

    /// <summary>The current tool mode.</summary>
    [JSExport]
    internal static string BuildMode() => BuildTool.Mode;

    /// <summary>The answer to a click on the ground as JSON (op, buildMode, guide), or an empty string.</summary>
    [JSExport]
    internal static string BuildClick(double x, double y, double z) => BuildTool.Click(x, y, z);

    /// <summary>The tool settings as JSON (mode, asset, r, dh, mat, p1).</summary>
    [JSExport]
    internal static string BuildState()
    {
        using var stream = new MemoryStream();
        using (var json = new Utf8JsonWriter(stream))
        {
            json.WriteStartObject();
            BuildTool.WriteState(json);
            json.WriteEndObject();
        }
        return Encoding.UTF8.GetString(stream.ToArray());
    }
}
