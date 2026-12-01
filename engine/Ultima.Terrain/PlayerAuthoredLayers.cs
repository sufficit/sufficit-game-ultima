namespace Ultima.Terrain;

/// <summary>
/// Composes the authored pose sent to the skin each frame: a garden action, otherwise a dance or
/// gesture over the crouch clips. Frame layout: [0] upper-body pose weight, [1] pelvis translation
/// weight, [2] leg weight, [3] arm weight, then <see cref="PlayerAuthoredPoses.Stride"/> values with an actor-space
/// rotation (x, y, z, w) per joint and the pelvis translation in metres. A joint whose skin bind is
/// known carries its posed rotation (bind followed by the clip delta); otherwise it carries the delta. Legs use the clip only
/// during actions; otherwise they keep the gameplay contact solve.
/// </summary>
internal sealed partial class PlayerAuthoredLayers
{
    internal const int Header = 4;
    // The source crouch is a hunched sneak. The Innerscene neck is longer than the source's,
    // so the full spine flexion folds the head down to the knees. Keep part of it.
    internal const double CrouchTorsoFlexion = .6;
    internal double[] Frame { get; } = new double[Header + PlayerAuthoredPoses.Stride];
    internal PlayerGestures Gestures { get; } = new();
    private readonly double[] _overlay = new double[PlayerAuthoredPoses.Stride];
    private double _crouchClock, _danceClock;

    /// <param name="delta">Seconds since the last frame.</param>
    /// <param name="actionProgress">Progress of the player's action from 0 to 1, or -1 without one.</param>
    /// <param name="speed">Travel speed in metres per second.</param>
    internal double[] Advance(double delta, double actionProgress, PlayerPosture posture, double speed)
    {
        Compose(delta, actionProgress, posture, speed);
        ComposeWithBind();
        return Frame;
    }

    private void Compose(double delta, double actionProgress, PlayerPosture posture, double speed)
    {
        var step = Math.Clamp(delta, 0, .05);
        Gestures.Advance(step, posture.Target == PlayerPosture.Kind.Standing && !posture.Airborne &&
            !posture.PreparingJump && speed <= .05 && actionProgress < 0);
        var crouch = posture.CrouchAmount;
        var dance = posture.DanceAmount;
        _danceClock = dance > 0 ? _danceClock + step : 0;
        _crouchClock = crouch > 0 ? _crouchClock + step : 0;
        var frame = Frame.AsSpan(Header);

        var getUp = SampleGetUp(posture.GetUpProgress, frame);
        if (getUp > 0)
        {
            // The legs and the pelvis height come from the clip until the gait takes over.
            (Frame[0], Frame[1], Frame[2], Frame[3]) = (getUp, getUp, getUp, getUp);
            return;
        }

        var action = SampleAction(actionProgress, _overlay);
        if (action > 0)
        {
            _overlay.CopyTo(frame);
            // Walking during an action keeps the feet on the contact solve.
            var standing = 1 - PlayerPose.SmoothStep(.05, .4, speed);
            (Frame[0], Frame[1], Frame[2], Frame[3]) = (action, action * standing, action * standing, action);
            return;
        }

        var (overlay, overlayWeight, overlayClock) = dance >= Gestures.Weight
            ? (PlayerAuthoredPoses.Dance, dance, _danceClock)
            : (Gestures.Shown, Gestures.Weight, Gestures.Clock);
        var weight = Math.Max(crouch, overlayWeight);
        Frame[2] = 0;
        Frame[3] = overlayWeight;
        if (weight <= 0 || overlay is null && crouch <= 0)
        {
            Frame[0] = Frame[1] = 0;
            return;
        }

        if (crouch > 0)
        {
            // Walking crouched blends from the idle crouch toward the forward cycle.
            PlayerAuthoredPoses.Sample(PlayerAuthoredPoses.CrouchIdle, _crouchClock, frame);
            var moving = PlayerPose.SmoothStep(.15, .8, speed);
            if (moving > 0)
            {
                PlayerAuthoredPoses.Sample(PlayerAuthoredPoses.CrouchFwd, _crouchClock, _overlay);
                PlayerAuthoredPoses.Blend(frame, _overlay, moving);
            }
            // Pelvis, spine_01, spine_03 and head. The player rig supplies relaxed arms and gait swing.
            for (var joint = 0; joint < 4; joint++) PlayerAuthoredPoses.Soften(frame, joint, CrouchTorsoFlexion);
        }
        if (overlay is not null && overlayWeight > 0)
        {
            PlayerAuthoredPoses.Sample(overlay, overlayClock, _overlay, overlay != PlayerAuthoredPoses.Yes);
            if (crouch > 0)
            {
                PlayerAuthoredPoses.Blend(frame, _overlay, overlayWeight / (overlayWeight + crouch));
                // Only the fading gesture supplies arm targets, from clavicle through wrist on each side.
                _overlay.AsSpan(4 * 4, 4 * 4).CopyTo(frame[(4 * 4)..]);
                _overlay.AsSpan(11 * 4, 4 * 4).CopyTo(frame[(11 * 4)..]);
            }
            else _overlay.CopyTo(frame);
        }
        Frame[0] = weight;
        // The crouch depth comes from the posture and the leg solve. Only the dance bobs the pelvis.
        Frame[1] = overlay == PlayerAuthoredPoses.Dance ? dance : 0;
        return;
    }

    internal void Reset()
    {
        Gestures.Reset();
        _action = null;
        (_crouchClock, _danceClock) = (0, 0);
        Array.Clear(Frame);
    }
}
