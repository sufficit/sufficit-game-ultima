using System.Runtime.InteropServices.JavaScript;

namespace Ultima.Terrain;

internal static partial class BrowserExports
{
    private static readonly double[] CorrectedArms = new double[PlayerArmClearance.OutputLength];

    [JSExport]
    internal static double[] CorrectPlayerArmClearance(double[] pose)
    {
        PlayerArmClearance.Correct(pose, CorrectedArms);
        return CorrectedArms;
    }
}
