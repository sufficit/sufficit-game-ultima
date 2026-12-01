using System.Runtime.InteropServices.JavaScript;

namespace Ultima.Terrain;

internal static partial class BrowserExports
{
    private static readonly WorldCarry Carry = new();
    private static readonly double[] CarryPose = new double[8];

    [JSExport]
    internal static int CarryKind(string asset) => WorldAssetPhysics.Kind(asset);

    [JSExport]
    internal static double CarryMass(string asset, double width, double height, double depth) =>
        WorldAssetPhysics.Mass(asset, width, height, depth);

    /// <summary>Root ball of an uprooted plant: radius, depth in metres and mass in kilograms.</summary>
    [JSExport]
    internal static double[] CarryRootBall(double halfX, double halfZ, double height)
    {
        var (radius, depth) = WorldAssetPhysics.RootBall(halfX, halfZ, height);
        return [radius, depth, WorldAssetPhysics.RootBallMass(halfX, halfZ, height)];
    }

    [JSExport]
    internal static int SelectCarryObject(double x, double y, double z, double yaw, double[] candidates) =>
        WorldCarry.Select(x, y, z, yaw, candidates);

    [JSExport]
    internal static bool CanHandleCarry() => !_posture.Airborne &&
        _posture.Target is PlayerPosture.Kind.Standing or PlayerPosture.Kind.Crouching;

    [JSExport]
    internal static double BeginCarry(int kind, double mass)
    {
        var arms = (_body.UpperArmScale + _body.ForearmScale) * .5;
        var capacity = WorldCarry.Capacity(_body.Mass, arms, _posture.JumpVigor);
        if (!Carry.TryBegin(kind, mass, capacity)) return -1;
        AuthoredLayers.Gestures.Reset();
        _movement.CarryEffort = Carry.Effort;
        _posture.JumpLoadScale = WorldCarry.JumpScale(Carry.Effort);
        return Carry.Effort;
    }

    [JSExport]
    internal static void EndCarry()
    {
        Carry.End();
        _movement.CarryEffort = 0;
        _posture.JumpLoadScale = 1;
    }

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
