using System.Runtime.InteropServices.JavaScript;

namespace Ultima.Terrain;

internal static partial class BrowserExports
{
    private static double MatchFootToSlope(double x, double z, double yaw, double ground, ref double pitch)
    {
        var reach = .165 * _player.Body.Height / 1.75;
        var dx = Math.Sin(yaw) * reach;
        var dz = Math.Cos(yaw) * reach;
        var toe = _world.Ground.Surface.Height(x + dx, z + dz);
        var heel = _world.Ground.Surface.Height(x - dx, z - dz);
        if (Math.Max(Math.Abs(toe - ground), Math.Abs(heel - ground)) < .001) return ground;
        var inclination = Math.Atan2(heel - toe, 2 * reach);
        // Steep lips are handled separately by the obstacle support query.
        pitch += Math.Clamp(inclination, -.32, .32);
        var tiltedRise = Math.Sin(pitch) * reach;
        // Match the surface under both ends of the sole while keeping the
        // ankle target in its planted world-space position.
        return Math.Max(ground, Math.Max(toe + tiltedRise, heel - tiltedRise));
    }

    [JSExport]
    internal static double[] SolveSupportedLegs(double ground, double previousY, double delta,
        double leftForward, double leftLift, double leftFloor, double leftSupport,
        double rightForward, double rightLift, double rightFloor, double rightSupport, double leftPitch, double rightPitch,
        double leftLateral, double rightLateral, double bodyDrop = 0)
    {
        PlayerPose.SolveLegs(LegResult, ground, previousY, delta, _player.Body.FloorOffset, _player.Body.HipHeight, _player.Body.FemurLength, _player.AnkleOffset,
            leftForward, leftLift, leftSupport, leftSupport > leftFloor,
            rightForward, rightLift, rightSupport, rightSupport > rightFloor,
            leftSupport > leftFloor ? 0 : leftPitch, rightSupport > rightFloor ? 0 : rightPitch,
            leftLateral, rightLateral, _player.Body.TibiaLength, bodyDrop);
        // Platforms and crouches set the pelvis directly; the swing easing resumes from here.
        _player.SwingEase.Remember(LegResult[0], ground);
        return LegResult;
    }
}
