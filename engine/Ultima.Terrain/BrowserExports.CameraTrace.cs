using System.Runtime.InteropServices.JavaScript;

namespace Ultima.Terrain;

internal static partial class BrowserExports
{
    private static TerrainVisibleGround? _visibleGround;
    private static readonly CameraTunnelGround TunnelGround = new();
    private static readonly double[] FirstPersonResult = new double[2];

    private static TerrainVisibleGround VisibleGround => _visibleGround ??= new(_surface);

    /// <summary>Registers a chunk mesh loaded from the renderer's cache, in the <c>Build</c> layout.</summary>
    [JSExport]
    internal static void RememberChunkMesh(int cx, int cz, byte[] bytes) => VisibleGround.Remember(cx, cz, bytes);

    /// <summary>Forgets a chunk mesh the renderer disposed.</summary>
    [JSExport]
    internal static void ForgetChunkMesh(int cx, int cz) => VisibleGround.Forget(cx, cz);

    /// <summary>
    /// Height of the drawn ground at (x, z). Tunnel chunks report the height field when
    /// <paramref name="exterior"/> is set and otherwise the floor reachable from <paramref name="footY"/>
    /// (NaN when there is no player).
    /// </summary>
    [JSExport]
    internal static double VisibleGroundHeight(double x, double z, bool exterior, double footY)
    {
        var (cx, cz) = TerrainVisibleGround.ChunkAt(x, z);
        if (_volumes.InChunk(cx, cz).Length == 0) return VisibleGround.Height(x, z);
        return exterior ? _surface.Height(x, z) : Floor(x, z, footY, !double.IsNaN(footY));
    }

    /// <summary>
    /// Camera distance allowed from (x, y, z) along the unit direction over <paramref name="length"/>,
    /// given the nearest mesh hit already found by the renderer.
    /// </summary>
    [JSExport]
    internal static double TraceCameraGround(double x, double y, double z, double dx, double dy, double dz,
        double length, double meshHit, bool tunnels, double footY)
    {
        var volumes = tunnels
            ? _volumes.TraceCamera(x, y, z, dx, dy, dz, meshHit, PlayerCameraTrace.Clearance)
            : [];
        TunnelGround.FootY = footY;
        return PlayerCameraTrace.Limit(x, y, z, dx, dy, dz, length, meshHit, volumes,
            tunnels ? TunnelGround : VisibleGround);
    }

    /// <summary>Clearance the renderer keeps around camera obstacles, in metres.</summary>
    [JSExport]
    internal static double CameraClearance() => PlayerCameraTrace.Clearance;

    /// <summary>First-person camera: [eye height in world space, yaw] for the root height and posture weights.</summary>
    [JSExport]
    internal static double[] FirstPersonView(double rootY, double alpha, double prone, double sit)
    {
        FirstPersonResult[0] = rootY + PlayerCameraTrace.EyeOffset(_body.EyeHeight, prone, sit);
        FirstPersonResult[1] = PlayerCameraTrace.FirstPersonYaw(alpha);
        return FirstPersonResult;
    }

    /// <summary>Whether a close camera at <paramref name="distance"/> from its target hides the player's body.</summary>
    [JSExport]
    internal static bool HidesPlayerBody(double distance) => distance < PlayerCameraTrace.HideBodyDistance;
}
