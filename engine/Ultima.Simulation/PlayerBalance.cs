using System.Numerics;
using Sufficit.Graphics.Physics;

namespace Ultima.Terrain;

// Player balance over the Sufficit.Graphics.Physics inverted-pendulum controller.
// Ground coordinates are character-space XZ metres; Y of the center is above the support plane.
internal sealed class PlayerBalance
{
    internal enum Profile { Normal, Drunk, Focused }
    // Values match Sufficit.Graphics.Physics.BalanceState so snapshots keep their numbering.
    internal enum State { Stable, Swaying, Stumbling, Fallen }

    // 120 Hz semi-implicit integration, at most six steps per render frame.
    internal const double Step = 1d / 120;
    // The game clamps the pendulum height more tightly than the package (.2 to 2 m).
    private const float MinHeight = .32f, MaxHeight = 1.4f;
    private readonly BalanceController _controller = new(PlayerSegmentMass.Gravity, step: Step);
    private Profile _mode;

    internal Profile Mode
    {
        get => _mode;
        set
        {
            _mode = value;
            _controller.Profile = value switch
            {
                Profile.Drunk => BalanceProfile.Drunk,
                Profile.Focused => BalanceProfile.Focused,
                _ => BalanceProfile.Normal
            };
        }
    }

    internal State Status => (State)_controller.State;
    internal Vector3 Center { get; private set; }
    internal Vector2 Capture => _controller.CapturePoint;
    internal double Margin => _controller.Margin;
    // The resting rig faces up with the head towards local -Z.
    internal double FallYaw => Status == State.Fallen ? Math.Atan2(-Capture.X, -Capture.Y) : 0;
    internal Vector2 Lean => _controller.Lean;

    internal void ResetDynamics()
    {
        Center = default;
        _controller.Reset();
    }

    // Contact impulse in newton-seconds; dividing by body mass gives a change in m/s.
    internal void Impulse(Vector2 impulse, double mass, double height) => _controller.Impulse(impulse, mass, height);

    internal State Advance(Vector3 center, Vector2 left, Vector2 right, Vector2 sole,
        double speed, double delta, bool supported, bool upright)
    {
        Center = center;
        var pendulum = center with { Y = Math.Clamp(center.Y, MinHeight, MaxHeight) };
        // Moving feet can provide the next support; the package budgets the speed term as a planned step.
        return (State)_controller.Advance(new BalanceInput(pendulum, left, right, sole, speed, delta, supported, upright));
    }

    // Capsule in sole-normalized space: a single footprint or the convex bridge of two.
    // Positive margin is inside this approximation of the support polygon.
    internal static double SupportMargin(Vector2 point, Vector2 left, Vector2 right, Vector2 sole) =>
        SupportPolygon.CapsuleMargin(point, left, right, sole);
}
