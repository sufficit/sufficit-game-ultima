using System.Runtime.InteropServices.JavaScript;

namespace Ultima.Terrain;

internal static partial class BrowserExports
{
    private static PlayerOutfit _outfit = new();
    private static readonly double[] OutfitMotion = new double[PlayerOutfit.MotionChannels];

    [JSExport]
    internal static int[] SceneCastColors(string identity) => PlayerOutfit.CastColors(identity);

    [JSExport]
    internal static int[] ChoosePlayerOutfit(string identity)
    {
        _outfit = new();
        return PlayerOutfit.Select(identity);
    }

    [JSExport]
    internal static double[] AdvancePlayerOutfit(double vx, double vz, double wind, double yaw, double phase, double delta, double windBearing)
    {
        _outfit.AdvanceFabric(vx, vz, wind, yaw, phase, delta, OutfitMotion, _posture.VerticalSpeed, _posture.Airborne, windBearing);
        return OutfitMotion;
    }
}
