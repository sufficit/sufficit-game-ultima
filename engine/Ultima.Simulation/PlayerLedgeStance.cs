namespace Ultima.Terrain;

// An elevated landing uses each shoe's footprint independently of the torso collision radius.
internal sealed class PlayerLedgeStance
{
    internal double Landing { get; private set; } = double.NegativeInfinity;
    internal int SupportingSide { get; private set; }
    internal double Lean { get; private set; }

    private readonly double[] _ankles = new double[10];
    private bool _hasPose, _inFlight;
    private int _lead;
    private readonly double[] _shoulderPitch = new double[2];
    private double _armRecovery;

    // Keep ankle targets in body space through flight. A world-space
    // planted gait contact can otherwise jump a full stride when input changes.
    internal void FollowFlight(Span<double> feet, Span<double> contact, PlayerFootContacts gait, PlayerPosture posture,
        double legLength, double yaw, double spacing, double shoeOffset, double delta)
    {
        var dt = Math.Clamp(delta, 0, .05);
        var airborne = posture.Airborne;
        if (airborne && !_inFlight) _lead = _ankles[0] >= _ankles[5] ? 0 : 1;
        _inFlight = airborne;
        var blend = airborne ? 1 - Math.Exp(-4 * dt) : 0;
        for (var side = 0; side < 2; side++)
        {
            var f = side * 4;
            var state = _ankles.AsSpan(side * 5, 5);
            if (_hasPose && airborne)
            {
                feet[f] = double.Lerp(state[0], 0, blend);
                feet[f + 1] = double.Lerp(state[1], 0, blend);
                contact[side] = double.Lerp(state[2], 0, blend);
                feet[8 + side] = double.Lerp(state[3], 0, blend);
                contact[2 + side] = state[4] + Math.IEEERemainder(-state[4], Math.Tau) * blend;
            }
            (state[0], state[1], state[2], state[3], state[4]) =
                (feet[f], feet[f + 1], contact[side], feet[8 + side], contact[2 + side]);
            if (airborne)
            {
                // Layer the jump stance on the cached gait once per frame.
                var sign = side * 2 - 1;
                var lead = side == _lead;
                var stride = legLength * posture.RunningStride;
                if (stride > 0)
                {
                    var phase = posture.FlightPhase;
                    var gather = PlayerPose.SmoothStep(.30, .97, phase);
                    var extend = PlayerPose.SmoothStep(.38, .90, phase);
                    // The leading shin reaches forward, then draws back toward
                    // contact. The pushing heel folds before its knee comes through.
                    feet[f] += stride * (lead ? .30 + .12 * extend - .27 * gather * gather : -.34 + .33 * gather);
                    feet[f + 1] += stride * (lead ? .37 * (1 - extend) : .08 + .21 * gather - .14 * gather * gather);
                    feet[8 + side] += posture.RunningStride * (lead ? -.11 * extend * (1 - gather) : .26 * (1 - gather));
                }
                contact[side] += sign * spacing * posture.StanceWidening;
                (feet[f + 2], feet[f + 3]) = PlayerLimbRetraction.SoleCentre(0, 0, yaw, sign,
                    spacing, contact[side], feet[f], shoeOffset, contact[2 + side]);
            }
        }
        if (airborne) gait.RememberFeet(feet, contact);
        else gait.SettleJump(feet, contact, spacing, shoeOffset, dt);
        _hasPose = true;
    }

    // Positive shoulder pitch moves the arm back alongside the forward knee.
    internal void CounterSwing(Span<double> pose, PlayerPosture posture, double delta)
    {
        const double recoveryDuration = .24;
        var stride = posture.RunningStride;
        var dt = Math.Clamp(delta, 0, .05);
        if (stride > 0)
        {
            var recover = PlayerPose.SmoothStep(.32, .97, posture.FlightPhase);
            var drive = stride * (1 - recover);
            pose[10 + _lead] = double.Lerp(pose[10 + _lead], .62, drive);
            pose[11 - _lead] = double.Lerp(pose[11 - _lead], -.38, drive);
            _armRecovery = recoveryDuration * stride;
        }
        // Ground contact can rephase the gait in one tick. Carry the displayed
        // shoulders across that boundary, then release them into the next swing.
        var retention = _armRecovery <= 0 ? 0 :
            PlayerPose.SmoothStep(0, recoveryDuration, _armRecovery) * Math.Exp(-15 * dt);
        for (var side = 0; side < 2; side++)
        {
            var target = pose[10 + side];
            _shoulderPitch[side] = pose[10 + side] = double.Lerp(target, _shoulderPitch[side], retention);
        }
        if (!posture.Airborne) _armRecovery = Math.Max(0, _armRecovery - dt);
    }

    internal void Update(PlayerMovement movement, PlayerPosture posture, Span<double> feet,
        double x, double z, double leftYaw, double rightYaw, double height, double ground, double delta)
    {
        Landing = double.NegativeInfinity;
        SupportingSide = 0;
        if (posture.HasElevatedFeet)
        {
            var altitude = posture.FeetAt(ground);
            var left = movement.SoleLanding(x + feet[2], z + feet[3], leftYaw, height, altitude);
            var right = movement.SoleLanding(x + feet[6], z + feet[7], rightYaw, height, altitude);
            Landing = Math.Max(left, right);
            if (!posture.Airborne && posture.Target == PlayerPosture.Kind.Standing && Landing >= altitude - .002)
                SupportingSide = left < Landing - .035 ? 1 : right < Landing - .035 ? -1 : 0;
        }
        if (SupportingSide == 0 && Lean == 0) return;
        Lean += (SupportingSide - Lean) * (1 - Math.Exp(-14 * Math.Clamp(delta, 0, .05)));
        if (Math.Abs(Lean) < .0001) Lean = 0;
        // Keep the same free ankle through release. On a transfer the signed blend
        // passes through neutral before the opposite knee starts lifting.
        if (Lean == 0) return;
        var free = Lean > 0 ? 0 : 4;
        var weight = Math.Abs(Lean);
        feet[free + 1] += height * .065 * weight;
        feet[free] -= height * .035 * weight;
    }
}
