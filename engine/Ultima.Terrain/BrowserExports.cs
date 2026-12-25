using System.Runtime.InteropServices.JavaScript;
using System.Runtime.Versioning;

namespace Ultima.Terrain;

[SupportedOSPlatform("browser")]
internal static partial class BrowserExports
{
    private static WorldGround _ground = new();

    [JSExport]
    internal static int[] CrossedAnimationMarks(double previous, double current, bool loops, double[] marks)
        => AnimationTimeline.Crossed(previous, current, loops, marks);

    [JSExport]
    internal static void Reset(bool authored) => _ground = new(authored);

    [JSExport]
    internal static double Height(double x, double z) => _ground.Surface.Height(x, z);

    [JSExport]
    internal static void AddDig(double x, double z) => _ground.Surface.AddDig(x, z);

    [JSExport]
    internal static void SetEdits(double[] values) => _ground.Surface.SetEdits(values);

    [JSExport]
    internal static byte[] Build(int cx, int cz)
    {
        var tunnels = _ground.Volumes.InChunk(cx, cz);
        if (tunnels.Length != 0)
        {
            _ground.Visible.Forget(cx, cz);
            return TerrainVolumeMesh.Build(_ground.Surface, _ground.Volumes, tunnels, cx, cz);
        }
        var mesh = TerrainMesh.Build(_ground.Surface, cx, cz);
        _ground.Visible.Remember(cx, cz, mesh);
        return mesh;
    }

    [JSExport]
    internal static void SetVolumes(double[] values) => _ground.Volumes.Set(values);

    [JSExport]
    internal static bool HasVolume(int cx, int cz) => _ground.Volumes.InChunk(cx, cz).Length != 0;

    [JSExport]
    internal static byte[] TraceVolumeCamera(double x, double y, double z, double dx, double dy, double dz,
        double distance, double clearance) => _ground.Volumes.TraceCamera(x, y, z, dx, dy, dz, distance, clearance);

    [JSExport]
    internal static bool CanCoverCarve(double x, double z, double radius, double roof)
        => _ground.Surface.CanCoverCarve(x, z, radius, roof);

    [JSExport]
    internal static double VolumeFloor(double x, double z, double foot, double reach)
        => _ground.Volumes.Floor(x, z, foot, reach);

    [JSExport]
    internal static void SetPaints(double[] values) => _ground.Palette.SetPaints(values);

    [JSExport]
    internal static string SoilItem(double x, double y, double z) => _ground.Palette.MaterialLabel(x, y, z);

    [JSExport]
    internal static byte[] RasterizePalette(int cx, int cz, int samples, int gutter, bool detailed)
        => _ground.Palette.Rasterize(cx, cz, samples, gutter, detailed);

    [JSExport]
    internal static double[] ExcavationFeatures(int cx, int cz) => _ground.Palette.ExcavationFeatures(cx, cz);

    [JSExport]
    internal static byte[] RasterizeRock(int size) => TerrainPalette.RockTexture(size);
}
