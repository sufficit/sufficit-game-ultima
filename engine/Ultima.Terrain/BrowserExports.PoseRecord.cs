using System.Runtime.InteropServices.JavaScript;

namespace Ultima.Terrain;

internal static partial class BrowserExports
{
    // See PlayerPoseRecord.Restorable; walk bounds are NaN outside a room.
    [JSExport]
    internal static bool RestorablePose(double x, double z, double yaw, double minX, double maxX, double minZ, double maxZ) =>
        PlayerPoseRecord.Restorable(x, z, yaw, minX, maxX, minZ, maxZ);

    // [x, z, yaw] rounded for storage, NaN when invalid. See PlayerPoseRecord.Quantize.
    [JSExport]
    internal static double[] QuantizePose(double x, double z, double yaw)
    {
        var result = new double[3];
        PlayerPoseRecord.Quantize(x, z, yaw, result);
        return result;
    }

    [JSExport]
    internal static double PoseWriteIntervalMs() => PlayerPoseRecord.WriteIntervalMs;
}
