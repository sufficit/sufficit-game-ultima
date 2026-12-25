using System.Runtime.InteropServices.JavaScript;

namespace Ultima.Terrain;

internal static partial class BrowserExports
{
    [JSExport]
    internal static double[] SolveSupportedLegs(double ground, double previousY, double delta,
        double leftForward, double leftLift, double leftFloor, double leftSupport,
        double rightForward, double rightLift, double rightFloor, double rightSupport, double leftPitch, double rightPitch,
        double leftLateral, double rightLateral, double bodyDrop = 0)
        => _player.SolveSupportedLegs(ground, previousY, delta, leftForward, leftLift, leftFloor, leftSupport,
            rightForward, rightLift, rightFloor, rightSupport, leftPitch, rightPitch, leftLateral, rightLateral, bodyDrop);
}
