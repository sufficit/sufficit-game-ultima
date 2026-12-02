using System.Runtime.InteropServices.JavaScript;

namespace Ultima.Terrain;

internal static partial class BrowserExports
{
    private static readonly WorldSceneCast Cast = new();

    /// <summary>Seats (x, z, yaw each) and meeting places (two seats each) of the authored scene.</summary>
    [JSExport]
    internal static void ConfigureSceneCast(double[] seats, double[] meetings) => Cast.Configure(seats, meetings);

    /// <summary>Remote avatar serials in roster order and open exchanges as pairs of roster indices.</summary>
    [JSExport]
    internal static void PlanSceneCast(int[] serials, int[] exchanges) => Cast.Plan(serials, exchanges);
}
