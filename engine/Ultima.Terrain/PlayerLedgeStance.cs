namespace Ultima.Terrain;

// An elevated landing uses each shoe's footprint independently of the torso collision radius.
internal sealed class PlayerLedgeStance
{
    internal double Landing { get; private set; } = double.NegativeInfinity;
    internal int SupportingSide { get; private set; }
    internal double Lean { get; private set; }

    private readonly double[] _ankles = new double[10];
    private double _landingBlendSeconds;
    private bool _hasPose;

    // Keep ankle targets in body space during a passive fall. A world-space
    // planted gait contact can otherwise jump a full stride when input changes.
    internal void FollowDrop(Span<double> feet, Span<double> contact, bool dropping,
        double yaw, double spacing, double shoeOffset, double delta)
    {
        var dt = Math.Clamp(delta, 0, .05);
        if (dropping) _landingBlendSeconds = .18;
        var blend = dropping ? 1 - Math.Exp(-4 * dt)
            : _landingBlendSeconds > 0 ? Math.Min(1, dt / _landingBlendSeconds) : 1;
        for (var side = 0; side < 2; side++)
        {
            var f = side * 4;
            var state = _ankles.AsSpan(side * 5, 5);
            if (_hasPose && _landingBlendSeconds > 0)
            {
                feet[f] = double.Lerp(state[0], dropping ? 0 : feet[f], blend);
                feet[f + 1] = double.Lerp(state[1], dropping ? 0 : feet[f + 1], blend);
                contact[side] = double.Lerp(state[2], dropping ? 0 : contact[side], blend);
                feet[8 + side] = double.Lerp(state[3], dropping ? 0 : feet[8 + side], blend);
                var angle = dropping ? 0 : contact[2 + side];
                contact[2 + side] = state[4] + Math.IEEERemainder(angle - state[4], Math.Tau) * blend;
                (feet[f + 2], feet[f + 3]) = PlayerLimbRetraction.SoleCentre(0, 0, yaw, side * 2 - 1,
                    spacing, contact[side], feet[f], shoeOffset, contact[2 + side]);
            }
            (state[0], state[1], state[2], state[3], state[4]) =
                (feet[f], feet[f + 1], contact[side], feet[8 + side], contact[2 + side]);
        }
        if (!dropping) _landingBlendSeconds = Math.Max(0, _landingBlendSeconds - dt);
        _hasPose = true;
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
