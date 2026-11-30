using System.Runtime.InteropServices.JavaScript;

namespace Ultima.Terrain;

internal static partial class BrowserExports
{
    // [0] pose weight, [1] pelvis translation weight, then PlayerAuthoredPoses.Stride values:
    // an actor-space rotation delta (x, y, z, w) per joint and the pelvis translation in metres.
    // The legs keep the gameplay contact solve, so the renderer applies only the joints listed
    // in AuthoredPoseJointMask.
    private static readonly double[] AuthoredPoseFrame = new double[2 + PlayerAuthoredPoses.Stride];
    private static double _authoredPoseClock;

    [JSExport]
    internal static double[] AdvancePlayerAuthoredPose(double delta)
    {
        var dance = _posture.DanceAmount;
        var crouch = _posture.CrouchAmount;
        var clip = dance >= crouch ? PlayerAuthoredPoses.Dance : PlayerAuthoredPoses.CrouchIdle;
        var weight = Math.Max(dance, crouch);
        if (weight <= 0)
        {
            _authoredPoseClock = 0;
            AuthoredPoseFrame[0] = AuthoredPoseFrame[1] = 0;
            return AuthoredPoseFrame;
        }
        _authoredPoseClock += Math.Clamp(delta, 0, .05);
        PlayerAuthoredPoses.Sample(clip, _authoredPoseClock, AuthoredPoseFrame.AsSpan(2));
        AuthoredPoseFrame[0] = weight;
        // The crouch depth comes from the posture and the leg solve. A dance bobs the pelvis.
        AuthoredPoseFrame[1] = clip == PlayerAuthoredPoses.Dance ? weight : 0;
        return AuthoredPoseFrame;
    }

    [JSExport]
    internal static string[] AuthoredPoseJoints() => PlayerAuthoredPoses.Joints;
}
