namespace Ultima.Terrain;

internal struct PlayerAnkleSwing
{
    private double _angle, _angularVelocity, _lastVelocity, _remaining;

    // An ankle carries the moving pivot. The foot retains angular momentum around it
    // until it plants, at which point the ground constraint owns its orientation.
    internal double Advance(double drive, double velocity, double lift, double reach, double delta)
    {
        var limit = Math.Min(.29, Math.Asin(Math.Min(1, lift / reach)));
        var elapsed = Math.Clamp(delta, 0, 6 * PlayerBalance.Step);
        if (elapsed == 0)
        {
            Constrain(limit);
            return _angle;
        }

        var acceleration = Math.Clamp((velocity - _lastVelocity) / elapsed, -16, 16);
        _lastVelocity = velocity;
        _remaining += elapsed;

        // Mass cancels between the torque about the ankle and its rotational inertia.
        // The effective lever includes the heel and the extra inertia of the shoe.
        var inverseLever = 1 / (1.4 * reach);
        while (_remaining + 1e-10 >= PlayerBalance.Step)
        {
            _remaining = Math.Max(0, _remaining - PlayerBalance.Step);
            var (sin, cos) = Math.SinCos(_angle);
            var passiveAcceleration = (PlayerSegmentMass.Gravity * cos + acceleration * sin) * inverseLever;
            _angularVelocity += (365 * (drive - _angle) - 18 * _angularVelocity + passiveAcceleration) * PlayerBalance.Step;
            _angle += _angularVelocity * PlayerBalance.Step;
            Constrain(limit);
        }

        // Apply the latest clearance even on renders that do not advance a simulation tick.
        Constrain(limit);
        return _angle;
    }

    private void Constrain(double limit)
    {
        var clamped = Math.Clamp(_angle, -limit, limit);
        if (_angle != clamped)
        {
            if (_angle * _angularVelocity > 0) _angularVelocity = 0;
            _angle = clamped;
        }
    }
}
