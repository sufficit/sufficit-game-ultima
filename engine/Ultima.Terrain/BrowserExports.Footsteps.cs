using System.Runtime.InteropServices.JavaScript;

namespace Ultima.Terrain;

internal static partial class BrowserExports
{
    // See WorldFootsteps.Touch: the shoe id is the renderer's node id; the ground is the drawn exterior surface and the
    // dust follows the world wind at the given clock and strength.
    [JSExport]
    internal static double[] TouchDirtTrack(int shoe, double x, double y, double z, double east, double north, double wetness,
        double rain, double seconds, double windStrength) =>
        _world.TouchTrack(shoe, x, y, z, east, north, wetness, rain, seconds, windStrength);

    [JSExport]
    internal static void ConfigureDust(double intensity, double spread, double variation) =>
        _world.Footsteps.ConfigureDust(intensity, spread, variation);

    // RGBA boot print atlas, see TerrainTrackMasks.
    [JSExport]
    internal static byte[] RasterizeTrackMasks() => TerrainTrackMasks.Rasterize();
}
