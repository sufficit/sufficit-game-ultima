using System.Runtime.InteropServices.JavaScript;

namespace Ultima.Terrain;

internal static partial class BrowserExports
{
    private static readonly WorldCarry Carry = new();
    private static readonly double[] CarryPose = new double[8];

    [JSExport]
    internal static int CarryKind(string asset) => WorldCarry.Kind(asset);

    [JSExport]
    internal static int SelectCarryObject(double x, double y, double z, double yaw, double[] candidates) =>
        WorldCarry.Select(x, y, z, yaw, candidates);

    [JSExport]
    internal static bool CanHandleCarry() => !_posture.Airborne &&
        _posture.Target is PlayerPosture.Kind.Standing or PlayerPosture.Kind.Crouching;

    [JSExport]
    internal static void BeginCarry(int kind)
    {
        AuthoredLayers.Gestures.Reset();
        Carry.Begin(kind);
    }

    [JSExport]
    internal static void EndCarry() => Carry.End();

    [JSExport]
    internal static double[] AdvanceCarry(double delta)
    {
        Carry.Advance(delta, CarryPose);
        return CarryPose;
    }

    [JSExport]
    internal static double[] CarryDropSite(double x, double z, double yaw, double halfX, double halfZ) =>
        WorldCarry.DropSite(x, z, yaw, halfX, halfZ);

    [JSExport]
    internal static double CarryDropHeight(double[] site, double height, double feet, double[] ground, double[] obstacles) =>
        WorldCarry.DropHeight(site[0], site[1], site[3], site[4], height, feet, ground, obstacles);
}
