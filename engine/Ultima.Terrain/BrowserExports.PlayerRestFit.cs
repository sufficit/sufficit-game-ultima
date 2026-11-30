using System.Runtime.InteropServices.JavaScript;

namespace Ultima.Terrain;

internal static partial class BrowserExports
{
    private static readonly double[] RestFitResult = new double[PlayerRestFit.OutputLength];

    [JSExport]
    internal static string[] RestFitJoints() => PlayerRestFit.Joints;

    /// <summary>Indexes into <see cref="RestFitJoints"/> of the bone rotated by each output segment.</summary>
    [JSExport]
    internal static int[] RestFitSegments() => PlayerRestFit.SegmentNodes;

    /// <summary>Solves the supine fit; see <see cref="PlayerRestFit"/> for the layouts.</summary>
    [JSExport]
    internal static double[] SolveRestFit(double[] input)
    {
        if (input.Length != PlayerRestFit.InputLength) throw new ArgumentException("Unexpected rest-fit input length.");
        PlayerRestFit.Solve(input, RestFitResult);
        return RestFitResult;
    }
}
