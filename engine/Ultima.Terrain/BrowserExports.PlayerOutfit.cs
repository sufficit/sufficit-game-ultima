using System.Runtime.InteropServices.JavaScript;

namespace Ultima.Terrain;

internal static partial class BrowserExports
{
    private static readonly double[] OutfitMotion = new double[PlayerOutfit.MotionChannels];

    [JSExport]
    internal static int[] SceneCastColors(string identity) => PlayerOutfit.CastColors(identity);

    [JSExport]
    internal static int[] ChoosePlayerOutfit(string identity)
    {
        _player.ResetOutfit();
        return PlayerOutfit.Select(identity);
    }

    [JSExport]
    internal static double[] AdvancePlayerOutfit(double vx, double vz, double wind, double yaw, double phase, double delta, double windBearing)
    {
        _player.Outfit.AdvanceFabric(vx, vz, wind, yaw, phase, delta, OutfitMotion, _player.Posture.VerticalSpeed, _player.Posture.Airborne, windBearing);
        return OutfitMotion;
    }
}
