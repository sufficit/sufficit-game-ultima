namespace Ultima.Terrain;

// Jump phases layered on the vertical motion: the legs load before takeoff,
// the limbs follow the flight, and the knees absorb the landing.
internal sealed partial class PlayerPosture
{
    // Seconds of grounded preparation for a tap or a fully held jump.
    internal const double TakeoffDelay = 0.10, MaxChargeTime = 0.28;
    // Seconds a press made in the air waits for the touchdown.
    internal const double JumpBufferTime = 0.12;
    // Seconds after the support leaves the feet, other than by a jump, in which a press still starts a jump.
    internal const double CoyoteTime = 0.10;
    // Metres per second at takeoff. The apex is about 0.62 m.
    internal const double TakeoffSpeed = 3.5;
    // Crouch fractions, on the same scale as the crouching posture.
    private const double TakeoffDip = 0.55, LandingDip = 0.60;
    // Seconds for the knees to reach the deepest landing flexion, and the
    // time constant of the recovery that follows.
    private const double LandingAttack = 0.06, LandingRecovery = 0.14;

    private const double VigorRecovery = .05;
    private double _takeoff = -1, _heldTime, _dip, _arms, _landing = -1, _landingStrength;
    private double _runningImpact;
    private double? _dropStartHeight;
    private double _launchHeight, _launchSpeed, _jumpWidening, _runTakeoff;
    internal double FlightPhase { get; private set; }
    internal double RunningStride { get; private set; }
    internal double StanceWidening { get; private set; }

    // Fraction of hip half-spacing added to each ankle. Finish gathering the
    // feet above the support, so the first loaded frame already has its stance.
    private void UpdateJumpStance(double landingHeight)
    {
        var reference = _verticalSpeed > 0 ? _launchHeight : landingHeight;
        RunningStride = 0;
        if (PoweredFlight && _runTakeoff > 0)
        {
            // At the apex phase is one half. On descent, predict impact speed
            // from remaining clearance so an elevated landing shortens recovery.
            var impactSpeed = Math.Sqrt(_verticalSpeed * _verticalSpeed +
                2 * PlayerSegmentMass.Gravity * Math.Max(0, _feet - landingHeight));
            var speedScale = _verticalSpeed >= 0 ? _launchSpeed : impactSpeed;
            FlightPhase = .5 * (1 - Math.Clamp(_verticalSpeed / Math.Max(.001, speedScale), -1, 1));
            RunningStride = _runTakeoff * PlayerPose.SmoothStep(0, .22, FlightPhase);
        }
        StanceWidening = PoweredFlight
            ? _jumpWidening * PlayerPose.SmoothStep(.055, .48, _feet - reference)
            : 0;
    }
    private bool _jumpHeld, _jumpReleased;

    internal bool PoweredFlight => _airborne && !_dropStartHeight.HasValue;
    // True while a press still jumps from the fall that began when the support left the feet. A frame that starts
    // inside the window counts: the tolerance keeps rounding from dropping the last frame of a window that holds a
    // whole number of frames (0.10 s is 5 frames at 50 Hz).
    internal bool LedgeJumpOpen => _airborne && _coyote > -1e-9;
    internal bool PreparingJump => _takeoff >= 0;
    internal double JumpVigor { get; private set; } = 1;
    internal double JumpLoadScale { get; set; } = 1;

    internal void SetJumpInput(bool down)
    {
        if (_jumpHeld == down) return;
        _jumpHeld = down;
        if (down) Jump();
        else if (_jumpRequested || PreparingJump) _jumpReleased = true;
    }

    internal void CancelJumpInput()
    {
        _jumpRequested = _jumpHeld = _jumpReleased = false;
        _jumpBuffer = 0;
        _coyote = -1;
        _takeoff = -1;
        _heldTime = 0;
    }

    // Vigor reduces the available impulse and makes tired jumps less consistent.
    internal static double LaunchSpeed(double charge, double vigor, double sample, PlayerJumpApproach approach = default)
        => (TakeoffSpeed + .65 * charge + approach.VerticalBoost) * (.72 + .28 * vigor)
            * (1 + (sample * 2 - 1) * (.018 + .052 * (1 - vigor)));

    // A grounded jump leaves from the support; the ledge jump from wherever the fall has taken the feet.
    private void LaunchJump(PlayerJumpApproach approach, double launchHeight)
    {
        var charge = Math.Clamp((_heldTime - TakeoffDelay) / (MaxChargeTime - TakeoffDelay), 0, 1);
        _verticalSpeed = _launchSpeed = LaunchSpeed(charge, JumpVigor, (jumpRandom ?? Random.Shared).NextDouble(), approach) * JumpLoadScale;
        JumpVigor = Math.Max(0, JumpVigor - (.11 + .07 * charge));
        _takeoff = -1;
        _heldTime = 0;
        _coyote = -1;
        _dropStartHeight = null;
        _airborne = true;
        _elevated = false;
        _feet = _launchHeight = launchHeight;
        _runTakeoff = PlayerPose.SmoothStep(PlayerMovement.NaturalWalkSpeed, 4.15, approach.Speed);
        _jumpWidening = .46 * (1 - PlayerPose.SmoothStep(.05, .45, approach.Speed));
    }

    private void Land(double impactSpeed)
    {
        _runningImpact = _dropStartHeight.HasValue ? 0 : _runTakeoff;
        _dropStartHeight = null;
        // A step down barely flexes the knees. A full jump lands at TakeoffSpeed.
        _landingStrength = LandingDip * Math.Clamp(impactSpeed / TakeoffSpeed, 0, 1.4);
        _landing = 0;
    }

    private void AdvanceJumpMotion(double step)
    {
        double armTarget;
        if (PreparingJump)
        {
            var progress = Math.Min(1, _takeoff / TakeoffDelay);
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
            // The arms rise with the ascent, return to the sides at the apex and trail slightly
            // behind in the fall. Held forward through the whole flight they read as a reach.
            armTarget = -1.25 * Math.Sqrt(rise) + 0.15 * fall;
        }
        else
        {
            if (_landing >= 0)
            {
                _landing += step;
                var envelope = _landing < LandingAttack ? _landing / LandingAttack
                    : Math.Exp(-(_landing - LandingAttack) / LandingRecovery);
                if (_runningImpact > 0)
                {
                    // A loaded knee continues flexing before it extends. Match
                    // the speed at the bottom of the dip on both sides of it.
                    var time = _landing / .105;
                    var compression = time * Math.Exp(1 - time);
                    envelope = double.Lerp(envelope, compression, _runningImpact);
                }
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
        if (_dropStartHeight is double start)
        {
            // Stepping into space carries the departing stance into flight. A mild
            // knee flexion develops as the body drops, then releases near the floor.
            return .18 * PlayerPose.SmoothStep(0, .18, start - _feet) *
                PlayerPose.SmoothStep(0, .16, height);
        }
        var rise = Math.Clamp(_verticalSpeed / TakeoffSpeed, -1, 1);
        return Math.Min(1, height * 5) * (0.55 + 0.45 * rise);
    }
}
