using System.Runtime.InteropServices.JavaScript;

namespace Ultima.Terrain;

internal static partial class BrowserExports
{
    [JSExport]
    internal static void UseNaturalGait() => _player.UseNaturalGait();

    [JSExport]
    internal static double[] SolvePlayerSkinLegs(double[] legs, double root, double support, double weight, double delta) =>
        _player.SolveSkinLegs(legs, root, support, weight, delta);
}
