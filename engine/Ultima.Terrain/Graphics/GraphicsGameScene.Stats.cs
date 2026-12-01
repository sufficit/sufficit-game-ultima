using System.Globalization;
using System.Text;
using Sufficit.Graphics.WebGpu;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    /// <summary>
    /// Statistics for the measurement probe as JSON: adapter, frame rate, draws, C# and encode milliseconds, triangles and,
    /// with GPU timing, the GPU milliseconds of the last read frame and of each pass. Written by hand for trimming and AOT.
    /// </summary>
    internal static string StatsJson(WebGpuStats stats)
    {
        static string Number(double? value) => value is { } v && double.IsFinite(v) ? v.ToString("0.###", CultureInfo.InvariantCulture) : "null";
        var json = new StringBuilder("{");
        json.Append("\"adapter\":\"").Append(stats.Adapter.Replace("\\", "\\\\").Replace("\"", "\\\"")).Append('"');
        json.Append(",\"fps\":").Append(Number(stats.Fps));
        json.Append(",\"draws\":").Append(stats.Draws);
        json.Append(",\"csharpMs\":").Append(Number(stats.CSharpMs));
        json.Append(",\"encodeMs\":").Append(Number(stats.EncodeMs));
        json.Append(",\"gpuMs\":").Append(Number(stats.GpuMs));
        json.Append(",\"passes\":{");
        var first = true;
        foreach (var pass in stats.Passes ?? [])
        {
            if (!first) json.Append(',');
            first = false;
            json.Append('"').Append(PassTiming.Label(pass.Kind)).Append("\":").Append(Number(pass.Ms));
        }
        return json.Append("}}").ToString();
    }
}
