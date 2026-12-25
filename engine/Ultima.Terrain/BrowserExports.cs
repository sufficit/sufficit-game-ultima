using System.Runtime.InteropServices.JavaScript;
using System.Runtime.Versioning;

namespace Ultima.Terrain;

[SupportedOSPlatform("browser")]
internal static partial class BrowserExports
{
    private static readonly WorldSession _world = new();

    [JSExport]
    internal static int[] CrossedAnimationMarks(double previous, double current, bool loops, double[] marks)
        => AnimationTimeline.Crossed(previous, current, loops, marks);

    [JSExport]
    internal static void Reset(bool authored) => _world.ResetGround(authored);

    [JSExport]
    internal static double Height(double x, double z) => _world.Ground.Surface.Height(x, z);

    [JSExport]
    internal static void AddDig(double x, double z) => _world.Ground.Surface.AddDig(x, z);

    [JSExport]
    internal static void SetEdits(double[] values) => _world.Ground.Surface.SetEdits(values);

    [JSExport]
    internal static byte[] Build(int cx, int cz)
    {
        var tunnels = _world.Ground.Volumes.InChunk(cx, cz);
        if (tunnels.Length != 0)
        {
            _world.Ground.Visible.Forget(cx, cz);
            return TerrainVolumeMesh.Build(_world.Ground.Surface, _world.Ground.Volumes, tunnels, cx, cz);
        }
        var mesh = TerrainMesh.Build(_world.Ground.Surface, cx, cz);
        _world.Ground.Visible.Remember(cx, cz, mesh);
        return mesh;
    }

    [JSExport]
    internal static void SetVolumes(double[] values) => _world.Ground.Volumes.Set(values);

    [JSExport]
    internal static bool HasVolume(int cx, int cz) => _world.Ground.Volumes.InChunk(cx, cz).Length != 0;

    [JSExport]
    internal static byte[] TraceVolumeCamera(double x, double y, double z, double dx, double dy, double dz,
        double distance, double clearance) => _world.Ground.Volumes.TraceCamera(x, y, z, dx, dy, dz, distance, clearance);

    [JSExport]
    internal static bool CanCoverCarve(double x, double z, double radius, double roof)
        => _world.Ground.Surface.CanCoverCarve(x, z, radius, roof);

    [JSExport]
    internal static double VolumeFloor(double x, double z, double foot, double reach)
        => _world.Ground.Volumes.Floor(x, z, foot, reach);

    [JSExport]
    internal static void SetPaints(double[] values) => _world.Ground.Palette.SetPaints(values);

    [JSExport]
    internal static string SoilItem(double x, double y, double z) => _world.Ground.Palette.MaterialLabel(x, y, z);

    [JSExport]
    internal static byte[] RasterizePalette(int cx, int cz, int samples, int gutter, bool detailed)
        => _world.Ground.Palette.Rasterize(cx, cz, samples, gutter, detailed);

    [JSExport]
    internal static double[] ExcavationFeatures(int cx, int cz) => _world.Ground.Palette.ExcavationFeatures(cx, cz);

    [JSExport]
    internal static byte[] RasterizeRock(int size) => TerrainPalette.RockTexture(size);
}
