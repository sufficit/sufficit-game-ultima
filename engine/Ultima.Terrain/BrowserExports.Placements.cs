using System.Runtime.InteropServices.JavaScript;

namespace Ultima.Terrain;

internal static partial class BrowserExports
{
    // See WorldPlacementTransform.Resolve; returns [scale x, scale y, scale z, yaw, tint].
    [JSExport]
    internal static double[] PlacementTransform(double scale, double rotation, double scaleX, double scaleY, double scaleZ,
        double heightM, double tintRgb, double rotationY, double baseHeight) =>
        WorldPlacementTransform.Resolve(scale, rotation, scaleX, scaleY, scaleZ, heightM, tintRgb, rotationY, baseHeight);

    // See WorldSceneryPlan.Settings: [count, min scale, max scale, max altitude, max slope, sink, min radius].
    [JSExport]
    internal static double[] SceneryScatter(string id) => WorldSceneryPlan.Settings(id);

    // See WorldAssetCanon.Size.
    [JSExport]
    internal static double AssetCanonicalSize(string id) => WorldAssetCanon.Size(id);

    // See WorldAssetCanon.Normalize; returns [scale, offset x, offset y, offset z].
    [JSExport]
    internal static double[] NormalizeAsset(double size, double minX, double minY, double minZ, double maxX, double maxY, double maxZ) =>
        WorldAssetCanon.Normalize(size, minX, minY, minZ, maxX, maxY, maxZ);
}
