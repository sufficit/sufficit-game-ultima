using System.Numerics;
using System.Runtime.InteropServices.JavaScript;

namespace Ultima.Terrain;

internal static partial class BrowserExports
{
    [JSExport]
    internal static double[] GardenPalmAnchors(double[] vertices, int[] indices, double[] query)
    {
        var result = new double[6];
        var scale = new Vector3((float)query[6], (float)query[7], (float)query[8]);
        for (var i = 0; i <= 3; i += 3)
        {
            var point = new Vector3((float)query[i], (float)query[i + 1], (float)query[i + 2]);
            var anchor = WorldPalmContact.Anchor(point * scale, vertices, indices, scale);
            (result[i], result[i + 1], result[i + 2]) = (anchor.X, anchor.Y, anchor.Z);
        }
        if (DragActive) _slidingPalms = new(vertices, indices, scale, result);
        return result;
    }

    [JSExport]
    internal static double GardenPalmBrace(double[] arms, double x, double y, double z, double yaw) =>
        WorldPalmContact.Brace(arms, new((float)x, (float)y, (float)z), (float)yaw);

    private static readonly double[] PalmSolve = new double[12];

    [JSExport]
    internal static double[] SolveGardenPalms(double[] arms)
    {
        if (DragActive) _palmGrip = new((arms[9] + arms[24]) * .5, (arms[11] + arms[26]) * .5);
        // Shoulder, elbow, palm, surface target and elbow pole for each arm, in world metres.
        for (var side = 0; side < 2; side++)
            PlayerSkinLegs.Solve(arms.AsSpan(side * 15, 15), PalmSolve.AsSpan(side * 6, 6));
        return PalmSolve;
    }

    [JSExport]
    internal static double[] MeasureGardenPalms(double[] errors) =>
        [WorldPalmContact.ErrorCm(errors[0], errors[1], errors[2]), WorldPalmContact.ErrorCm(errors[3], errors[4], errors[5])];
}
