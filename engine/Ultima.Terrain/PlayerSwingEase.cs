namespace Ultima.Terrain;

/// <summary>
/// Smooths the walking pelvis height relative to the ground. Before, the pelvis dropped up to 2.8 cm
/// in one frame as the swinging foot reached for its next contact and rose 2.6 cm in one frame when
/// the trailing foot left the ground, which showed as a hitch in the dressed avatar's head.
/// A swinging leg may now lower the pelvis by at most <see cref="DropSpeed"/>, and the pelvis rises by
/// at most <see cref="RiseSpeed"/>. Supporting legs still lower it at once, so planted feet stay on
/// the ground. Heights are metres above the ground under the body; speeds are metres per second.
/// </summary>
internal sealed class PlayerSwingEase
{
    internal const double DropSpeed = .6, RiseSpeed = .6;
    // Supports further apart than this, as on a slope or a step, keep the immediate solve. Easing
    // there let a landing foot fall short of its target and slide once the pelvis caught up.
    internal const double LevelTolerance = .005;
    private double _previous = double.NaN;

    internal (double Floor, double Ceiling) Limits(double ground, double delta, double leftSupport, double rightSupport,
        bool enabled = true) =>
        enabled && double.IsFinite(_previous) && delta > 0 && Math.Abs(leftSupport - rightSupport) <= LevelTolerance
            ? (ground + _previous - DropSpeed * delta, ground + _previous + RiseSpeed * delta)
            : (double.NegativeInfinity, double.PositiveInfinity);

    internal void Remember(double height, double ground) => _previous = height - ground;

    internal void Reset() => _previous = double.NaN;
}
