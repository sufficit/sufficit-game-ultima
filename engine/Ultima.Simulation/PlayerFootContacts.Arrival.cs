namespace Ultima.Terrain;

internal sealed partial class PlayerFootContacts
{
    private readonly Foot[] _arrivalFeet = new Foot[2];
    private double _arrivalTime;

    // A turn or a new stance phase can request a distant foothold just as a jump ends.
    // Approach it in world space; keep an already stationary contact at its impact point.
    internal void SettleJump(Span<double> feet, Span<double> contact, double spacing, double shoeOffset, double dt)
    {
        if (_arrivalTime <= 0) return;
        var (sin, cos) = Math.SinCos(_yaw);
        var handoff = Math.Min(1, dt / _arrivalTime);
        for (var i = 0; i < 2; i++)
        {
            var previous = _arrivalFeet[i];
            var next = _feet[i].Last;
            var distance = double.Hypot(next.X - previous.X, next.Z - previous.Z);
            var weight = distance > 0 ? Math.Clamp(2.5 * dt / distance, handoff, 1) : 1;
            var foot = new Foot(double.Lerp(previous.X, next.X, weight), double.Lerp(previous.Z, next.Z, weight),
                previous.Yaw + Math.Clamp(Math.IEEERemainder(next.Yaw - previous.Yaw, Math.Tau), -8 * dt, 8 * dt),
                previous.Lift + Math.Clamp(next.Lift - previous.Lift, -2 * dt, 2 * dt),
                previous.Pitch + Math.Clamp(next.Pitch - previous.Pitch, -8 * dt, 8 * dt));
            WriteFoot(feet, contact, i, i == 0 ? -spacing : spacing, shoeOffset, sin, cos, foot);
            _feet[i].Last = _arrivalFeet[i] = foot;
        }
        _arrivalTime = Math.Max(0, _arrivalTime - dt);
    }
}
