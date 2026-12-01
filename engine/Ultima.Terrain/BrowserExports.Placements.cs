using System.Runtime.InteropServices.JavaScript;

namespace Ultima.Terrain;

internal static partial class BrowserExports
{
    // See WorldPlacementTransform.Resolve; returns [scale x, scale y, scale z, yaw, tint].
    [JSExport]
    internal static double[] PlacementTransform(double scale, double rotation, double scaleX, double scaleY, double scaleZ,
        double heightM, double tintRgb, double rotationY, double baseHeight) =>
        WorldPlacementTransform.Resolve(scale, rotation, scaleX, scaleY, scaleZ, heightM, tintRgb, rotationY, baseHeight);
}
