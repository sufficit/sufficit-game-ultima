using System.Runtime.InteropServices.JavaScript;

namespace Ultima.Terrain;

internal static partial class BrowserExports
{
    [JSExport]
    internal static int[] SceneCastColors(string identity) => PlayerOutfit.CastColors(identity);

    [JSExport]
    internal static int[] ChoosePlayerOutfit(string identity)
    {
        _player.ResetOutfit();
        return PlayerOutfit.Select(identity);
    }

    [JSExport]
    internal static double[] AdvancePlayerOutfit(double vx, double vz, double wind, double yaw, double phase, double delta, double windBearing) =>
        _player.AdvanceOutfit(vx, vz, wind, yaw, phase, delta, windBearing);
}
