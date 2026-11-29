using Sufficit.Graphics.Physics;
using Ultima.Models.Core;

namespace Ultima.Terrain;

// Secondary motion of the trunk, head and arms as chained Sufficit.Graphics.Physics pendulums.
// Angles are radians added to the pose channels; the balance lean drives the targets.
internal sealed class PlayerLimbPendulums
{
    // Joint offsets stay within ±0.2 rad. The clamp keeps the angular velocity, unlike the
    // package joint limits, which stop the rod; the game tuning depends on that rebound.
    private const double Limit = .20;
    private DampedPendulum _thorax, _head;
    private readonly DampedPendulum[] _arms = new DampedPendulum[6];
    private FixedStepper _stepper = new(PlayerBalance.Step);

    internal void Reset()
    {
        _thorax = _head = default;
        Array.Clear(_arms);
        _stepper.Reset();
    }

    internal void Apply(HumanoidBody body, Span<double> pose, Span<double> gait, double tilt, double delta)
    {
        var table = PlayerSegmentMass.Table;
        double Fraction(BodySegment segment) => table[segment].Fraction;
        var upper = body.Height * body.ArmLengthRatio * body.UpperArmRatio;
        var lower = body.Height * body.ArmLengthRatio - upper;
        var thorax = Segment(body.Mass * (Fraction(BodySegment.Thorax) + Fraction(BodySegment.Abdomen)),
            body.ShoulderHeight - body.HipHeight, 48, 10);
        var head = Segment(body.Mass * Fraction(BodySegment.Head), body.Height * .14, 48, 12);
        var upperArm = Segment(body.Mass * (Fraction(BodySegment.UpperArm) + Fraction(BodySegment.Forearm) + Fraction(BodySegment.Hand)),
            upper, 44, 8);
        var forearm = Segment(body.Mass * (Fraction(BodySegment.Forearm) + Fraction(BodySegment.Hand)), lower, 34, 7);
        var hand = Segment(body.Mass * Fraction(BodySegment.Hand), body.Height * .095, 28, 7);
        for (var steps = _stepper.Advance(delta); steps > 0; steps--)
        {
            StepJoint(ref _thorax, thorax, tilt * .55);
            StepJoint(ref _head, head, -_thorax.Angle);
            for (var side = 0; side < 2; side++)
            {
                var i = side * 3;
                StepJoint(ref _arms[i], upperArm, -tilt * 1.3);
                StepJoint(ref _arms[i + 1], forearm, -_arms[i].Angle);
                StepJoint(ref _arms[i + 2], hand, -_arms[i + 1].Angle);
            }
        }
        pose[2] += _thorax.Angle;
        pose[4] += _head.Angle;
        for (var side = 0; side < 2; side++)
        {
            var i = side * 3;
            pose[10 + side] += _arms[i].Angle;
            gait[8 + side] += _arms[i + 1].Angle;
            gait[10 + side] += _arms[i + 2].Angle;
        }
    }

    // A rod with its center of mass at mid-span, without package joint limits.
    private static PendulumSegment Segment(double mass, double span, double stiffness, double damping) =>
        new(mass, span, .5, stiffness, damping);

    private static void StepJoint(ref DampedPendulum joint, in PendulumSegment segment, double target)
    {
        joint.Step(segment, target, PlayerBalance.Step, PlayerSegmentMass.Gravity);
        joint.Angle = Math.Clamp(joint.Angle, -Limit, Limit);
    }
}
