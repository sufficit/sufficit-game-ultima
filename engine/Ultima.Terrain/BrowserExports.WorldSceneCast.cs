using System.Runtime.InteropServices.JavaScript;

namespace Ultima.Terrain;

internal static partial class BrowserExports
{
    /// <summary>Seats (x, z, yaw each) and meeting places (two seats each) of the authored scene.</summary>
    [JSExport]
    internal static void ConfigureSceneCast(double[] seats, double[] meetings) => _world.Cast.Configure(seats, meetings);

    /// <summary>Remote avatar serials in roster order and open exchanges as pairs of roster indices.</summary>
    [JSExport]
    internal static void PlanSceneCast(int[] serials, int[] exchanges) => _world.Cast.Plan(serials, exchanges);

    /// <summary>Open exchanges visit the attendant at the counter when one is assigned.</summary>
    [JSExport]
    internal static void PlanSceneCastWithHost(int[] serials, int[] exchanges, int hostIndex) => _world.Cast.Plan(serials, exchanges, hostIndex);
}
