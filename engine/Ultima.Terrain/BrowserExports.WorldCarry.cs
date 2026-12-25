using System.Runtime.InteropServices.JavaScript;

namespace Ultima.Terrain;

internal static partial class BrowserExports
{
    private static readonly double[] CarryPose = new double[WorldCarry.PoseLength];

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

    /// <summary>Radius in metres still bare where a plant was uprooted, after the given days.</summary>
    [JSExport]
    internal static double CarryBarePatch(double radius, double days) => WorldAssetPhysics.BarePatchRadius(radius, days);

    [JSExport]
    internal static double CarryGripRadius(int kind, double reach, double depth) => WorldCarry.GripRadius(kind, reach, depth);

    [JSExport]
    internal static double CarryGripClosure(double inward, double reach, double applied, double shoulderHalf, double palmHalf) =>
        WorldCarry.GripClosure(inward, reach, applied, shoulderHalf, palmHalf);

    [JSExport]
    internal static int SelectCarryObject(double x, double y, double z, double yaw, double[] candidates) =>
        WorldCarry.Select(x, y, z, yaw, candidates, surfaceContact: true);

    [JSExport]
    internal static bool CanHandleCarry() => !_player.Posture.Airborne &&
        _player.Posture.Target is PlayerPosture.Kind.Standing or PlayerPosture.Kind.Crouching;

    [JSExport]
    internal static double BeginCarry(int kind, double mass, double grip, double span, double height)
    {
        if (DragActive || !WorldCarry.LiftableSize(span, height) || !_player.Carry.TryBegin(kind, mass, CarryCapacity(), grip)) return -1;
        _player.AuthoredLayers.Gestures.Reset();
        _player.Movement.CarryEffort = _player.Carry.Effort;
        _player.Posture.JumpLoadScale = WorldCarry.JumpScale(_player.Carry.Effort);
        return _player.Carry.Effort;
    }

    [JSExport]
    internal static void EndCarry()
    {
        EndGardenDrag();
        _player.Carry.End();
        _player.Movement.CarryEffort = 0;
        _player.Posture.JumpLoadScale = 1;
    }

    private static double CarryCapacity() =>
        WorldCarry.Capacity(_player.Body.Mass, (_player.Body.UpperArmScale + _player.Body.ForearmScale) * .5, _player.Posture.JumpVigor);

    [JSExport]
    internal static double[] AdvanceCarry(double delta)
    {
        _player.Carry.Advance(delta, CarryPose);
        return CarryPose;
    }

    /// <summary>Advances the object in the player's hands; true while its arms still move.</summary>
    internal static bool AdvanceCarry(PlayerCarry held, double delta) => held.Advance(_player.Carry, delta);

    /// <summary>Puts the held object down on the ground or tunnel floor under the site, when it fits there.</summary>
    internal static bool PutDownCarry(PlayerCarry held, double[] site, double feet, double knee, double[] obstacles)
    {
        var tunnels = WorldHasTunnels();
        return held.PutDown(site, feet, (x, z) => tunnels ? VolumeFloor(x, z, feet, knee) : Height(x, z), obstacles);
    }

    [JSExport]
    internal static double[] CarryDropSite(double x, double z, double yaw, double halfX, double halfZ) =>
        WorldCarry.DropSite(x, z, yaw, halfX, halfZ);

    [JSExport]
    internal static double CarryDropHeight(double[] site, double height, double feet, double[] ground, double[] obstacles) =>
        WorldCarry.DropHeight(site[0], site[1], site[3], site[4], height, feet, ground, obstacles);
}
