using System.Runtime.InteropServices.JavaScript;

namespace Ultima.Terrain;

internal static partial class BrowserExports
{
    private static readonly PlayerStepSurfaces StepSurfaces = new();

    /// <summary>Replaces the steppable obstacles; see <see cref="PlayerStepSurfaces"/> for the layout.</summary>
    [JSExport]
    internal static void SetStepSurfaces(double[] values) => StepSurfaces.Set(values);

    /// <summary>
    /// Support height under a player's sole at (x, z), at least <paramref name="ground"/>.
    /// Pass NaN as <paramref name="yaw"/> to query the sole centre only.
    /// </summary>
    [JSExport]
    internal static double StepSurfaceAt(double x, double z, double ground, double yaw) =>
        StepSurfaces.At(x, z, ground, yaw, _body.Height, _kneeHeight + .01,
            // A static lambda is created once; the method group of an instance would reserve a delegate on every call.
            static (minY, maxY, floor) => _movement.CanStep(minY, maxY, floor));

    private static readonly double[] PlayerSupportResult = new double[3];

    /// <summary>
    /// Supports under both soles of the player's character frame and the camera floor.
    /// Returns [left support, right support, camera floor] in metres. The camera follows the
    /// ground and platforms under both feet, without the hip's motion; <paramref name="footGap"/>
    /// is the sole clearance added to it.
    /// </summary>
    [JSExport]
    internal static double[] SolvePlayerSupport(double[] frame, double facing, double footGap)
    {
        double ground = frame[24], leftFloor = frame[27], rightFloor = frame[32];
        var left = StepSurfaceAt(frame[25], frame[26], leftFloor, facing + frame[39]);
        var right = StepSurfaceAt(frame[30], frame[31], rightFloor, facing + frame[40]);
        var platform = left > leftFloor && right > rightFloor ? Math.Min(left, right) : ground;
        (PlayerSupportResult[0], PlayerSupportResult[1], PlayerSupportResult[2]) = (left, right, Math.Max(ground, platform) + footGap);
        return PlayerSupportResult;
    }
}
