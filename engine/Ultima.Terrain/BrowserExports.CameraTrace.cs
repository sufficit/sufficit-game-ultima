using System.Runtime.InteropServices.JavaScript;

namespace Ultima.Terrain;

internal static partial class BrowserExports
{
    private static readonly double[] FirstPersonResult = new double[2];

    /// <summary>Registers a chunk mesh loaded from the renderer's cache, in the <c>Build</c> layout.</summary>
    [JSExport]
    internal static void RememberChunkMesh(int cx, int cz, byte[] bytes) => _world.Ground.Visible.Remember(cx, cz, bytes);

    /// <summary>Forgets a chunk mesh the renderer disposed.</summary>
    [JSExport]
    internal static void ForgetChunkMesh(int cx, int cz) => _world.Ground.Visible.Forget(cx, cz);

    /// <summary>
    /// Height of the drawn ground at (x, z). Tunnel chunks report the height field when
    /// <paramref name="exterior"/> is set and otherwise the floor reachable from <paramref name="footY"/>
    /// (NaN when there is no player).
    /// </summary>
    [JSExport]
    internal static double VisibleGroundHeight(double x, double z, bool exterior, double footY)
        => _world.Ground.VisibleHeight(x, z, exterior, footY, _player.Body.KneeHeight);

    /// <summary>
    /// Camera distance allowed from (x, y, z) along the unit direction over <paramref name="length"/>,
    /// given the nearest mesh hit already found by the renderer.
    /// </summary>
    [JSExport]
    internal static double TraceCameraGround(double x, double y, double z, double dx, double dy, double dz,
        double length, double meshHit, bool tunnels, double footY)
        => _world.Ground.LimitCamera(x, y, z, dx, dy, dz, length, meshHit, tunnels, footY, _player.Body.KneeHeight);

    /// <summary>Clearance the renderer keeps around camera obstacles, in metres.</summary>
    [JSExport]
    internal static double CameraClearance() => PlayerCameraTrace.Clearance;

    /// <summary>First-person camera: [eye height in world space, yaw] for the root height and posture weights.</summary>
    [JSExport]
    internal static double[] FirstPersonView(double rootY, double alpha, double prone, double sit)
    {
        FirstPersonResult[0] = rootY + PlayerCameraTrace.EyeOffset(_player.Body.EyeHeight, prone, sit);
        FirstPersonResult[1] = PlayerCameraTrace.FirstPersonYaw(alpha);
        return FirstPersonResult;
    }

    /// <summary>Whether a close camera at <paramref name="distance"/> from its target hides the player's body.</summary>
    [JSExport]
    internal static bool HidesPlayerBody(double distance) => distance < PlayerCameraTrace.HideBodyDistance;
}
