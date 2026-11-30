using System.Runtime.InteropServices.JavaScript;

namespace Ultima.Terrain;

internal static partial class BrowserExports
{
    private static readonly double[] LegRotationResult = new double[2 * PlayerLegRotations.OutputStride];

    /// <summary>
    /// Solves one or two articulated legs; see <see cref="PlayerLegRotations"/> for the layout.
    /// The renderer batches both legs of a character into one call.
    /// </summary>
    [JSExport]
    internal static double[] LegRotations(double[] input, int legs)
    {
        PlayerLegRotations.Write(input, LegRotationResult, Math.Clamp(legs, 0, 2));
        return LegRotationResult;
    }
}
