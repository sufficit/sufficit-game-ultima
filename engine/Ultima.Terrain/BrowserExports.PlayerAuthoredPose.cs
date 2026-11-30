using System.Runtime.InteropServices.JavaScript;

namespace Ultima.Terrain;

internal static partial class BrowserExports
{
    // [0] pose weight, [1] pelvis translation weight, then PlayerAuthoredPoses.Stride values:
    // an actor-space rotation delta (x, y, z, w) per joint and the pelvis translation in metres.
    // The renderer applies the upper body and pelvis. The legs keep the gameplay contact solve.
    private static readonly double[] AuthoredPoseFrame = new double[2 + PlayerAuthoredPoses.Stride];
    private static readonly double[] AuthoredOverlay = new double[PlayerAuthoredPoses.Stride];
    private static readonly PlayerGestures Gestures = new();
    private static double _crouchClock, _danceClock;
    // The source crouch is a hunched sneak. The Innerscene neck is longer than the source's,
    // so the full spine flexion folds the head down to the knees. Keep part of it.
    internal const double CrouchTorsoFlexion = .6;

    [JSExport]
    internal static double[] AdvancePlayerAuthoredPose(double delta)
    {
        var step = Math.Clamp(delta, 0, .05);
        Gestures.Advance(step, _posture.Target == PlayerPosture.Kind.Standing && !_posture.Airborne &&
            !_posture.PreparingJump && _movement.Speed <= .05);
        var crouch = _posture.CrouchAmount;
        var dance = _posture.DanceAmount;
        var (overlay, overlayWeight, overlayClock) = dance >= Gestures.Weight
            ? (PlayerAuthoredPoses.Dance, dance, _danceClock)
            : (Gestures.Shown, Gestures.Weight, Gestures.Clock);
        var weight = Math.Max(crouch, overlayWeight);
        _danceClock = dance > 0 ? _danceClock + step : 0;
        _crouchClock = crouch > 0 ? _crouchClock + step : 0;
        if (weight <= 0 || overlay is null && crouch <= 0)
        {
            AuthoredPoseFrame[0] = AuthoredPoseFrame[1] = 0;
            return AuthoredPoseFrame;
        }

        var frame = AuthoredPoseFrame.AsSpan(2);
        if (crouch > 0)
        {
            // Walking crouched blends from the idle crouch toward the forward cycle.
            PlayerAuthoredPoses.Sample(PlayerAuthoredPoses.CrouchIdle, _crouchClock, frame);
            var moving = PlayerPose.SmoothStep(.15, .8, _movement.Speed);
            if (moving > 0)
            {
                PlayerAuthoredPoses.Sample(PlayerAuthoredPoses.CrouchFwd, _crouchClock, AuthoredOverlay);
                PlayerAuthoredPoses.Blend(frame, AuthoredOverlay, moving);
            }
            // Pelvis, spine_01, spine_03 and head. The arms keep their actor-space pose.
            for (var joint = 0; joint < 4; joint++) PlayerAuthoredPoses.Soften(frame, joint, CrouchTorsoFlexion);
        }
        if (overlay is not null && overlayWeight > 0)
        {
            PlayerAuthoredPoses.Sample(overlay, overlayClock, AuthoredOverlay);
            if (crouch > 0) PlayerAuthoredPoses.Blend(frame, AuthoredOverlay, overlayWeight / (overlayWeight + crouch));
            else AuthoredOverlay.CopyTo(frame);
        }
        AuthoredPoseFrame[0] = weight;
        // The crouch depth comes from the posture and the leg solve. Only the dance bobs the pelvis.
        AuthoredPoseFrame[1] = overlay == PlayerAuthoredPoses.Dance ? dance : 0;
        return AuthoredPoseFrame;
    }

    [JSExport]
    internal static string[] AuthoredPoseJoints() => PlayerAuthoredPoses.Joints;
}
