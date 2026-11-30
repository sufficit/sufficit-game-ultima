using System.Runtime.InteropServices.JavaScript;

namespace Ultima.Terrain;

internal static partial class BrowserExports
{
    /// <summary>Whether a catalog asset always blocks the player.</summary>
    [JSExport]
    internal static bool IsSolidAsset(string asset) => WorldObstacleRules.IsSolid(asset);

    /// <summary>Label of a blocking asset, or an empty string when it does not block.</summary>
    [JSExport]
    internal static string ObstacleLabel(string asset, bool planted) => WorldObstacleRules.Label(asset, planted) ?? "";

    /// <summary>Trunk radius per unit of scale for assets that block only at their trunk, or 0.</summary>
    [JSExport]
    internal static double ObstacleTrunkScale(string asset) => WorldObstacleRules.TrunkScale(asset);

    /// <summary>Collision circles (x, z, radius) for a measured object; empty when it does not block.</summary>
    [JSExport]
    internal static double[] ObstacleCircles(double x, double z, double yaw, double halfX, double halfZ, double minY,
        double maxY, double fixedRadius) =>
        WorldObstacleRules.Circles(x, z, yaw, halfX, halfZ, minY, maxY, fixedRadius);
}
