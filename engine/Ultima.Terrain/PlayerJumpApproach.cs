namespace Ultima.Terrain;

// Horizontal approach speed in metres per second and signed rise per metre.
internal readonly record struct PlayerJumpApproach(double Speed, double Grade)
{
    internal const double ProbeDistance = .50;

    // Fast approaches add push-off. A rising or falling surface contributes a bounded
    // vertical component from ground travel. Horizontal velocity is handled separately.
    internal double VerticalBoost =>
        .14 * Math.Min(Speed, 4.15) + Math.Clamp(.48 * Speed * Grade, -.38, .38);

    internal static double MeasureGrade(double height, double trailingHeight)
    {
        var rise = height - trailingHeight;
        // A curb or platform edge is a step, not an approach ramp.
        return Math.Abs(rise) <= .30 ? rise / ProbeDistance : 0;
    }
}
