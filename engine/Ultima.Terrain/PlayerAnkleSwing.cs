using Sufficit.Graphics.Physics;

namespace Ultima.Terrain;

// Foot pitch about the ankle during a swing. The rest pose is a horizontal sole and the
// clearance limit changes every frame, so this stays a game model on the package stepper.
internal struct PlayerAnkleSwing
{
    private double _angle, _angularVelocity, _lastVelocity;
    private FixedStepper _stepper;

    /// <summary>A swing that starts from the pitch the foot already has, in radians, as after heel-off.</summary>
    internal static PlayerAnkleSwing From(double angle) => new() { _angle = angle };

    // An ankle carries the moving pivot. The foot retains angular momentum around it
    // until it plants, at which point the ground constraint owns its orientation.
    internal double Advance(double drive, double velocity, double lift, double reach, double delta)
    {
        if (_stepper.Step == 0) _stepper = new FixedStepper(PlayerBalance.Step);
        var limit = Math.Min(Math.Max(.29, Math.Abs(_angle)), Math.Asin(Math.Min(1, lift / reach)));
        var elapsed = Math.Clamp(delta, 0, _stepper.MaxSteps * _stepper.Step);
        if (elapsed == 0)
        {
            Constrain(limit);
            return _angle;
        }

        var acceleration = Math.Clamp((velocity - _lastVelocity) / elapsed, -16, 16);
        _lastVelocity = velocity;

        // Mass cancels between the torque about the ankle and its rotational inertia.
        // The effective lever includes the heel and the extra inertia of the shoe.
        var inverseLever = 1 / (1.4 * reach);
        for (var steps = _stepper.Advance(elapsed); steps > 0; steps--)
        {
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
