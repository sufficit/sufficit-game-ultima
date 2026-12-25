using System.Runtime.InteropServices.JavaScript;

namespace Ultima.Terrain;

internal static partial class BrowserExports
{

    /// <summary>Replaces the steppable obstacles; see <see cref="PlayerStepSurfaces"/> for the layout.</summary>
    [JSExport]
    internal static void SetStepSurfaces(double[] values) => _player.StepSurfaces.Set(values);

    /// <summary>
    /// Support height under a player's sole at (x, z), at least <paramref name="ground"/>.
    /// Pass NaN as <paramref name="yaw"/> to query the sole centre only.
    /// </summary>
    [JSExport]
    internal static double StepSurfaceAt(double x, double z, double ground, double yaw) => _player.StepSurfaceAt(x, z, ground, yaw);

    /// <summary>
    /// Supports under both soles of the player's character frame and the camera floor.
    /// Returns [left support, right support, camera floor] in metres. The camera follows the
    /// ground and platforms under both feet, without the hip's motion; <paramref name="footGap"/>
    /// is the sole clearance added to it.
    /// </summary>
    [JSExport]
    internal static double[] SolvePlayerSupport(double[] frame, double facing, double footGap)
        => _player.SolveSupport(frame, facing, footGap);
}
