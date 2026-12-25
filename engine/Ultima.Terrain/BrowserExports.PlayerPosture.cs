using System.Runtime.InteropServices.JavaScript;

namespace Ultima.Terrain;

internal static partial class BrowserExports
{
    [JSExport]
    internal static void ResetPlayerPosture() => _player.ResetPosture();

    [JSExport]
    internal static double[] AdvancePlayerPosture(double x, double z, double support, double delta, double phase, double weight,
        bool hasTunnels)
        => _player.AdvancePosture(_world.Ground, x, z, support, delta, phase, weight, hasTunnels);

    [JSExport]
    internal static void ClearPlayerInput(bool keepPad) => _player.ClearInput(keepPad);

    internal static bool ApplyPlayerInputKey(string code, bool down, bool canJump = false)
        => _player.SetKey(code, down, canJump);
}
