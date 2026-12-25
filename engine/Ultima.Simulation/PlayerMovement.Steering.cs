namespace Ultima.Terrain;

internal sealed partial class PlayerMovement
{
    // Radians per second. The travel heading turns through an arc while the
    // character is moving, so a change of direction keeps its momentum.
    internal const double WalkSteerRate = 12;
    internal const double RunSteerRate = 8;
    // Metres per second. Below this pace the heading follows the input at once.
    private const double SteerSnapSpeed = 0.4;
    // Normalised stick deflection. Walking pace scales linearly up to JogStart,
    // then blends into the running pace, which is reached at RunStart.
    internal const double JogStart = 0.70;
    internal const double RunStart = 0.98;

    // Inward roll in radians, based on the resolved ground path.
    internal double TurnLean { get; private set; }

    private void SetGroundTravel(double x, double z, double delta, bool freeTurn)
    {
        if (delta <= 0) return;
        var lean = NaturalGait && freeTurn ? PlayerTurn.TravelLean(_travelX, _travelZ, x, z, delta) : 0;
        TurnLean += (lean - TurnLean) * (1 - Math.Exp(-12 * delta));
        (_travelX, _travelZ) = (x, z);
    }

    private void Steer(double headingX, double headingZ, double delta, bool snap)
    {
        if (snap || _speed < SteerSnapSpeed || (_directionX == 0 && _directionZ == 0))
        {
            (_directionX, _directionZ) = (headingX, headingZ);
            return;
        }
        var current = Math.Atan2(_directionX, _directionZ);
        var turn = Math.IEEERemainder(Math.Atan2(headingX, headingZ) - current, Math.Tau);
        var pace = PlayerPose.SmoothStep(WalkingSpeed, RunningSpeed, _speed);
        var limit = (WalkSteerRate + (RunSteerRate - WalkSteerRate) * pace) * delta;
        if (Math.Abs(turn) <= limit)
        {
            (_directionX, _directionZ) = (headingX, headingZ);
            return;
        }
        (_directionX, _directionZ) = Math.SinCos(current + Math.CopySign(limit, turn));
    }

    // Metres per second for the current input. Shift runs. A stick selects any
    // pace between walking and running. A slowed character only walks.
    private double TargetSpeed(double magnitude, double analog, bool sprint)
    {
        var walk = WalkingSpeed * magnitude;
        var requested = SpeedScale != 1 ? walk * SpeedScale : sprint ? RunningSpeed * magnitude :
            walk + (RunningSpeed - WalkingSpeed) * PlayerPose.SmoothStep(JogStart, RunStart, analog);
        return CarryEffort == 0 ? requested : WorldCarry.LoadedSpeed(walk, requested, CarryEffort);
    }
}
