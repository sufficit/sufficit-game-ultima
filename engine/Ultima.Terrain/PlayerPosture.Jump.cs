namespace Ultima.Terrain;

// Jump phases layered on the vertical motion: the legs load before takeoff,
// the limbs follow the flight, and the knees absorb the landing.
internal sealed partial class PlayerPosture
{
    // Seconds between the jump command and the feet leaving the ground.
    internal const double TakeoffDelay = 0.10;
    // Metres per second at takeoff. The apex is about 0.62 m.
    internal const double TakeoffSpeed = 3.5;
    // Crouch fractions, on the same scale as the crouching posture.
    private const double TakeoffDip = 0.55, LandingDip = 0.60;
    // Seconds for the knees to reach the deepest landing flexion, and the
    // time constant of the recovery that follows.
    private const double LandingAttack = 0.06, LandingRecovery = 0.14;

    private double _takeoff, _dip, _arms, _landing = -1, _landingStrength;

    internal bool PreparingJump => _takeoff > 0;

    private void Land(double impactSpeed)
    {
        // A step down barely flexes the knees. A full jump lands at TakeoffSpeed.
        _landingStrength = LandingDip * Math.Clamp(impactSpeed / TakeoffSpeed, 0, 1.4);
        _landing = 0;
    }

    private void AdvanceJumpMotion(double step)
    {
        double armTarget;
        if (_takeoff > 0)
        {
            var progress = 1 - _takeoff / TakeoffDelay;
            _dip = TakeoffDip * progress * progress * (3 - 2 * progress);
            // Positive values swing the arms back. Negative values raise them forward.
            armTarget = 0.55;
        }
        else if (_airborne)
        {
            _dip *= Math.Exp(-30 * step);
            _landing = -1;
            var rise = Math.Clamp(_verticalSpeed / TakeoffSpeed, 0, 1);
            var fall = Math.Clamp(-_verticalSpeed / TakeoffSpeed, 0, 1);
            armTarget = -0.35 - 0.85 * rise - 0.20 * fall;
        }
        else
        {
            if (_landing >= 0)
            {
                _landing += step;
                var envelope = _landing < LandingAttack ? _landing / LandingAttack
                    : Math.Exp(-(_landing - LandingAttack) / LandingRecovery);
                _dip = _landingStrength * envelope;
                if (_landing > LandingAttack && _dip < .002) (_dip, _landing) = (0, -1);
            }
            else _dip = 0;
            armTarget = 0;
        }
        _arms += (armTarget - _arms) * (1 - Math.Exp(-16 * step));
        if (armTarget == 0 && Math.Abs(_arms) < .001) _arms = 0;
    }

    // The knees tuck most while rising and open before the ground returns.
    // Height above the support gates the pose so it starts and ends at zero.
    private double Tuck(double height)
    {
        var rise = Math.Clamp(_verticalSpeed / TakeoffSpeed, -1, 1);
        return Math.Min(1, height * 5) * (0.55 + 0.45 * rise);
    }
}
