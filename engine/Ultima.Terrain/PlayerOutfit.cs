namespace Ultima.Terrain;

internal sealed class PlayerOutfit
{
    private static readonly int[] Shirts = [0x355A73, 0x8A533F, 0x41634F, 0x6F5073, 0xAA7840, 0x455C56];
    private static readonly int[] Trousers = [0x333B42, 0x52534D, 0x5B4A38, 0x39495F, 0x4D454A];
    private static readonly int[] Boots = [0x332A25, 0x252729, 0x523C2D];
    private double _angle, _velocity;
    private double _fore, _side, _foreVelocity, _sideVelocity, _previousYaw;
    private bool _hasYaw;

    internal static int[] Select(string identity)
    {
        uint seed = 2166136261;
        foreach (var character in identity)
            seed = unchecked((seed ^ character) * 16777619);
        return [Shirts[seed % Shirts.Length], Trousers[(seed >> 9) % Trousers.Length],
            Boots[(seed >> 17) % Boots.Length], (int)((seed >> 23) & 1)];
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

    // World velocity is measured in metres per second. The two cloth
    // coefficients are signed, normalized offsets in the avatar's frame.
    internal void AdvanceFabric(double vx, double vz, double wind, double yaw, double phase, double delta, Span<double> output)
    {
        var dt = Math.Clamp(delta, 0, .05);
        var speed = Math.Sqrt(vx * vx + vz * vz);
        var forward = vx * Math.Sin(yaw) + vz * Math.Cos(yaw);
        var side = vx * Math.Cos(yaw) - vz * Math.Sin(yaw);
        var turn = _hasYaw && dt > 0 ? Math.IEEERemainder(yaw - _previousYaw, Math.Tau) / dt : 0;
        _hasYaw = true;
        _previousYaw = yaw;
        var stride = Math.Min(speed, 4);
        var foreTarget = -.36 * forward - wind * Math.Cos(yaw) + .07 * stride * Math.Cos(phase * 2);
        var sideTarget = -.34 * side - .14 * turn + wind * Math.Sin(yaw) + .10 * stride * Math.Sin(phase);

        StepFabric(ref _fore, ref _foreVelocity, foreTarget, dt);
        StepFabric(ref _side, ref _sideVelocity, sideTarget, dt);
        output[0] = Advance(speed, wind, yaw, dt);
        output[1] = _fore;
        output[2] = _side;
    }

    private static void StepFabric(ref double offset, ref double velocity, double target, double dt)
    {
        target = Math.Clamp(target, -.85, .85);
        for (var remaining = dt; remaining > 0;)
        {
            var step = Math.Min(remaining, 1d / 120);
            velocity += (95 * (target - offset) - 11 * velocity) * step;
            offset = Math.Clamp(offset + velocity * step, -1, 1);
            remaining -= step;
        }
    }
}
