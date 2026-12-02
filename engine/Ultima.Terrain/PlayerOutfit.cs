namespace Ultima.Terrain;

internal sealed class PlayerOutfit
{
    private static readonly int[] Shirts = [0x355A73, 0x8A533F, 0x41634F, 0x6F5073, 0xAA7840, 0x455C56];
    private static readonly int[] Trousers = [0x333B42, 0x52534D, 0x5B4A38, 0x39495F, 0x4D454A];
    private static readonly int[] Boots = [0x332A25, 0x252729, 0x523C2D];
    private double _angle, _velocity;
    internal const int MotionChannels = 10;
    private readonly PlayerGarmentResponse _shirt = new(126, 13, 1);
    private readonly PlayerGarmentResponse _trousers = new(163, 16, .82);
    private readonly PlayerGarmentResponse _hood = new(85, 10, 1.10);
    private double _previousYaw, _previousVerticalSpeed, _weatherTime;
    private bool _hasYaw, _wasAirborne;

    private static uint Seed(string identity)
    {
        uint seed = 2166136261;
        foreach (var character in identity)
            seed = unchecked((seed ^ character) * 16777619);
        return seed;
    }

    internal static int[] Select(string identity)
    {
        var seed = Seed(identity);
        return [Shirts[seed % Shirts.Length], Trousers[(seed >> 9) % Trousers.Length],
            Boots[(seed >> 17) % Boots.Length], (int)((seed >> 23) & 1)];
    }

    private static readonly int[] Complexions = [0xD99D81, 0xC79780, 0xAC795E, 0x8F624E, 0x714D39, 0xA87860];
    private static readonly int[] Hair = [0x39251B, 0x1B1919, 0x865435, 0xAE8962, 0x756964, 0x51372A];

    // The cast seed is independent of the player's appearance and fabric simulation.
    internal static int[] CastColors(string identity)
    {
        var seed = Seed(identity);
        var outfit = Select(identity);
        return [outfit[0], outfit[1], outfit[2], Complexions[(seed >> 12) % Complexions.Length], Hair[(seed >> 20) % Hair.Length]];
    }

    internal double Advance(double speed, double weatherWind, double yaw, double delta)
    {
        // Reduced pendulum model for a short cloth tail. Speed is metres per
        // second. Wind is the world weather intensity, projected onto facing.
        const double length = .28, gravity = 9.81;
        var airflow = Math.Clamp(speed - 3 * weatherWind * Math.Cos(yaw), -6, 6);
        var dragTorque = .85 * airflow * Math.Abs(airflow);
        var dt = Math.Clamp(delta, 0, .05);
        for (var elapsed = 0d; elapsed < dt;)
        {
            var step = Math.Min(1d / 120, dt - elapsed);
            _velocity += (dragTorque - gravity / length * Math.Sin(_angle) - 7 * _velocity) * step;
            _angle = Math.Clamp(_angle + _velocity * step, -.15, .65);
            elapsed += step;
        }
        return _angle;
    }

    // Speeds are metres per second. The packet carries scarf angle in radians,
    // followed by signed fore, side and lift offsets for shirt, trousers and hood.
    // Fore offset per metre per second of forward speed.
    internal const double ForwardDrag = .22;

    internal void AdvanceFabric(double vx, double vz, double wind, double yaw, double phase, double delta,
        Span<double> output, double verticalSpeed = 0, bool airborne = false, double windBearing = 0)
    {
        var dt = Math.Clamp(delta, 0, .05);
        _weatherTime = (_weatherTime + dt) % Math.Tau;
        var sin = Math.Sin(yaw);
        var cos = Math.Cos(yaw);
        var speed = Math.Sqrt(vx * vx + vz * vz);
        var forward = vx * sin + vz * cos;
        var side = vx * cos - vz * sin;
        var turn = _hasYaw && dt > 0 ? Math.IEEERemainder(yaw - _previousYaw, Math.Tau) / dt : 0;
        var impact = _wasAirborne && !airborne ? Math.Clamp(-_previousVerticalSpeed / 3.5, 0, 1) : 0;
        var fall = airborne ? Math.Clamp(-verticalSpeed / 3.5, -1, 1) : 0;
        var flutter = wind * (.18 + .10 * Math.Sin(_weatherTime * 4) + .06 * Math.Sin(_weatherTime * 7));
        var stride = Math.Min(speed, 4);
        // Walking air barely moves cotton: at the walking pace the hem trails a little and the
        // steps do the rest. The earlier gain held the hem out behind like a skirt at 1.75 m/s.
        var foreTarget = -ForwardDrag * forward - 2.20 * wind * Math.Cos(yaw - windBearing);
        var sideTarget = -.38 * side - .17 * turn + 2.20 * wind * Math.Sin(yaw - windBearing);
        var step = Math.Cos(phase * 2) * stride;
        var shift = Math.Sin(phase) * stride;
        _shirt.Advance(output[1..4], foreTarget + .12 * step, sideTarget + .14 * shift,
            .84 * fall + .06 * step + flutter, impact, dt);
        _trousers.Advance(output[4..7], foreTarget + .20 * step, sideTarget - .18 * shift,
            .67 * fall + .09 * step + .38 * flutter, impact, dt);
        _hood.Advance(output[7..10], foreTarget - .09 * step, sideTarget + .07 * shift,
            .93 * fall + .04 * step + 1.65 * flutter, impact, dt);

        _hasYaw = true;
        _previousYaw = yaw;
        _wasAirborne = airborne;
        _previousVerticalSpeed = verticalSpeed;
        output[0] = Advance(speed, wind, yaw - windBearing, dt);
    }
}
