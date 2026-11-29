namespace Ultima.Terrain;

/// <summary>Three normalized garment offsets integrated in the avatar's local frame.</summary>
internal sealed class PlayerGarmentResponse(double stiffness, double damping, double drag)
{
    private double _fore, _side, _lift;
    private double _foreSpeed, _sideSpeed, _liftSpeed;

    internal void Advance(Span<double> output, double fore, double side, double lift, double impact, double dt)
    {
        // The body has stopped on touchdown. Loose cloth keeps its downward momentum.
        _liftSpeed -= 9 * drag * impact;
        Step(ref _fore, ref _foreSpeed, fore * drag, dt);
        Step(ref _side, ref _sideSpeed, side * drag, dt);
        Step(ref _lift, ref _liftSpeed, lift * drag, dt);
        output[0] = _fore;
        output[1] = _side;
        output[2] = _lift;
    }

    private void Step(ref double offset, ref double velocity, double target, double dt)
    {
        target = Math.Clamp(target, -.92, .92);
        for (var remaining = dt; remaining > 0;)
        {
            var step = Math.Min(remaining, 1d / 120);
            velocity += (stiffness * (target - offset) - damping * velocity) * step;
            var next = offset + velocity * step;
            offset = Math.Clamp(next, -1, 1);
            if (offset != next) velocity = 0;
            remaining -= step;
        }
    }
}
