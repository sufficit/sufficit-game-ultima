namespace Ultima.Terrain;

// An elevated landing uses each shoe's footprint independently of the torso collision radius.
internal sealed class PlayerLedgeStance
{
    internal double Landing { get; private set; } = double.NegativeInfinity;
    internal int SupportingSide { get; private set; }
    internal double Lean { get; private set; }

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
        if (SupportingSide == 0) return;
        var free = SupportingSide > 0 ? 0 : 4;
        var weight = Math.Abs(Lean);
        feet[free + 1] += height * .065 * weight;
        feet[free] -= height * .035 * weight;
    }
}
