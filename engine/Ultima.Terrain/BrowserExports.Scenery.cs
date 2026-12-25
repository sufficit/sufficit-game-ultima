using System.Runtime.InteropServices;
using System.Runtime.InteropServices.JavaScript;

namespace Ultima.Terrain;

internal static partial class BrowserExports
{
    private static readonly double[] ScatterResult = new double[TerrainScatter.Header + TerrainScatter.Batch * TerrainScatter.Channels];

    [JSExport]
    internal static double[] ScatterBatch(double state, int remaining, int attempts, bool tree, bool workshop,
        double guardianX, double guardianZ, double minRadius, double maxAltitude, double maxSlope,
        double minScale, double maxScale, double sink)
    {
        TerrainScatter.Fill(ScatterResult, _ground.Surface, (uint)state, remaining, attempts, tree, workshop,
            guardianX, guardianZ, minRadius, maxAltitude, maxSlope, minScale, maxScale, sink);
        return ScatterResult;
    }

    private static readonly double[] ScatterPlanResult = new double[TerrainScatterPlan.PlanSize];

    /// <summary>
    /// Scatter settings for <paramref name="kind"/> (tree, workshop or instances) seeded by <paramref name="seedId"/>;
    /// see <see cref="TerrainScatterPlan"/> for the layout. Pass NaN for options the caller did not set.
    /// </summary>
    [JSExport]
    internal static double[] ScatterPlan(string kind, string seedId, double count, double minRadius, double maxAltitude,
        double maxSlope, double minScale, double maxScale, double sink)
    {
        TerrainScatterPlan.Fill(ScatterPlanResult, kind, seedId, count, minRadius, maxAltitude, maxSlope, minScale, maxScale, sink);
        return ScatterPlanResult;
    }

    [JSExport]
    internal static double[] LooseStoneScatterPlan(string seedId, double prototypeSize)
    {
        TerrainScatterPlan.LooseStones(ScatterPlanResult, seedId, prototypeSize);
        return ScatterPlanResult;
    }

    [JSExport]
    internal static byte[] RasterizeBark(int size) => TerrainSceneryTextures.Bark(size);

    [JSExport]
    internal static byte[] RasterizeFoliage(int size) => TerrainSceneryTextures.Foliage(size);

    [JSExport]
    internal static byte[] RasterizeWater(int size) => TerrainSceneryTextures.Water(size);

    [JSExport]
    internal static byte[] RasterizeBump(byte[] height, int size, double strength)
        => TerrainSceneryTextures.Bump(MemoryMarshal.Cast<byte, float>(height), size, strength);

    [JSExport]
    internal static byte[] PrepareMesh(byte[] positions, double[] effects)
        => TerrainMeshEffects.Prepare(positions, effects);

    private static TerrainCrowd? _crowd;

    [JSExport]
    internal static double[] CreateCrowd(int count, double[] heights)
        => (_crowd = new(_ground.Surface, count, heights)).Positions;

    [JSExport]
    internal static int[] CullCrowd(double x, double y, double z, double[] planes, int renderHeight,
        double fieldOfView, double fps)
        => _crowd!.Cull(x, y, z, planes, renderHeight, fieldOfView, fps);
}
