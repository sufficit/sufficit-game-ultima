namespace Ultima.Terrain;

internal sealed partial class PlayerPosture(Random? jumpRandom = null)
{
    internal enum Kind { Standing, Crouching, Crawling, Lying, Sitting, Fallen, Dancing }
    internal Kind Target { get; private set; }
    internal double SpeedScale => GettingUp || _recovering && _prone > .18 ? 0 : Target switch
    {
        Kind.Crouching => .58, Kind.Crawling => .36 * _crawl, Kind.Lying or Kind.Sitting or Kind.Fallen => 0, _ => 1
    };
    // Posture channels 0 to 10, then the procedural joint targets in PlayerPosture.Joints.cs.
    internal const int ChannelCount = JointsStart + JointCount;
    // Metres the pelvis drops in a full crouch. Matches the authored Crouch_Idle_Loop
    // (0.447 m on the 1.8 m source mannequin) scaled to the 1.75 m default body.
    internal const double CrouchDepth = .42;
    // Metres the pelvis drops for a full takeoff or landing flexion.
    internal const double JumpFlexDepth = .28;
    private bool _jumpRequested, _airborne, _elevated, _recovering;
    // Seconds a press made in the air still has to wait for the touchdown; 0 when there is none.
    private double _jumpBuffer;
    // Seconds left in the ledge window (CoyoteTime), counted down in flight; negative once it is closed.
    private double _coyote = -1;
    private double _feet, _verticalSpeed, _cameraSupport = double.NaN;
    // Smaller support changes stay within normal stepping. Larger drops need gravity.
    private const double UnsupportedDrop = .18;
    internal bool HasElevatedFeet => _airborne || _elevated;
    internal bool JumpPending => _jumpRequested || PreparingJump;
    internal bool NeedsJumpCeiling => JumpPending || _airborne;
    internal double FeetAt(double support) => HasElevatedFeet ? _feet : support;
    private double _crouch, _prone, _sit, _crawl, _dance, _fallTime, _fallYaw;
    // Blend weights of the authored crouch and dance poses, from 0 to 1.
    internal double CrouchAmount => _crouch;
    internal double DanceAmount => _dance;
    internal bool Airborne => _airborne;
    internal double VerticalSpeed => _airborne ? _verticalSpeed : 0;
    internal bool CanBalance => (Target is Kind.Standing or Kind.Crouching or Kind.Dancing) && _prone + _sit < .15;

    /// <summary>Walking ends a dance. Other postures keep their own movement rules.</summary>
    internal void StopDancing()
    {
        if (Target == Kind.Dancing) Target = Kind.Standing;
    }

    internal void Fall(double yaw)
    {
        if (Target == Kind.Fallen) return;
        CancelJumpInput();
        Target = Kind.Fallen;
        _frontPhase = _backPhase = _frontBrace = _backBrace = _floorFlex = 0;
        _fallTime = 0;
        _fallYaw = yaw;
    }

    internal void Toggle(Kind target)
    {
        if (Target == Kind.Fallen || (_airborne && target != Kind.Crouching)) return;
        var lying = Target == Kind.Lying;
        Target = Target == target ? Kind.Standing : target;
        if (lying && Target == Kind.Standing) BeginGetUp();
    }

    private void Jump()
    {
        if (PreparingJump || _jumpRequested) return;
        // The feet are committed in flight: a press in the air waits for the touchdown for JumpBufferTime instead
        // of being dropped, so a press just before landing jumps on landing. For a standing character inside the
        // ledge window the press is a request like one made on the ground, and AdvanceHeight launches it from the
        // falling feet.
        if (_airborne && !(LedgeJumpOpen && Target == Kind.Standing))
        {
            _jumpBuffer = JumpBufferTime;
            return;
        }
        if (Target == Kind.Standing)
        {
            _jumpRequested = true;
            _jumpReleased = false;
        }
        else if (Target != Kind.Fallen || _prone >= .98)
        {
            _recovering = Target == Kind.Fallen;
            var lying = Target == Kind.Lying;
            Target = Kind.Standing;
            if (lying) BeginGetUp();
        }
    }

    internal void Advance(Span<double> pose, double support, double ceiling, double dt, double phase, double gaitWeight,
        double landingSurface = double.NegativeInfinity, PlayerJumpApproach approach = default)
    {
        var step = Math.Clamp(dt, 0, .05);
        AdvanceHeight(support, ceiling, landingSurface, step, approach);
        if (!_airborne && !PreparingJump && Target != Kind.Fallen)
            JumpVigor = Math.Min(1, JumpVigor + VigorRecovery * step);
        AdvanceJumpMotion(step);
        UpdateJumpStance(Math.Max(support, landingSurface));
        AdvanceGetUp(step);

        var response = 1 - Math.Exp(-11 * step);
        _crouch = Blend(_crouch, Target == Kind.Crouching, response);
        if (Target == Kind.Fallen)
        {
            _fallTime += step;
            // Approximate the supported fall as an accelerating tilt until the calibrated ground pose.
            _prone = Math.Max(_prone, Math.Min(1, .5 * PlayerSegmentMass.Gravity * _fallTime * _fallTime / 1.35));
        }
        else if (_recovering) _prone = Blend(_prone, false, response);
        else AdvanceFloorPose(step);
        if (_prone == 0)
        {
            _fallYaw = 0;
            _recovering = false;
        }
        _sit = Blend(_sit, Target == Kind.Sitting, response);
        _dance = Blend(_dance, Target == Kind.Dancing, 1 - Math.Exp(-7 * step));
        if (Target == Kind.Fallen || _recovering) _crawl = Blend(_crawl, false, response);
        var swing = Math.Sin(phase) * _crawl * gaitWeight;
        pose[0] = (double)Target;
        pose[1] = HasElevatedFeet ? Math.Max(0, _feet - support) : 0;
        pose[2] = _crouch * CrouchDepth + _dip * JumpFlexDepth;
        pose[3] = _prone;
        pose[4] = _sit + (1 - _sit) * _floorFlex;
        pose[5] = swing;
        // Extend toward the surface that will catch the descent, including elevated furniture.
        var landingClearance = _verticalSpeed <= 0 ? Math.Max(0, _feet - Math.Max(support, landingSurface)) : pose[1];
        pose[6] = _airborne ? Tuck(landingClearance) : 0;
        pose[7] = _crawl;
        pose[8] = _fallYaw;
        pose[9] = Math.Max(0, _cameraSupport - support);
        pose[10] = _arms;
        WriteJoints(pose);
    }

    private void AdvanceHeight(double support, double ceiling, double landingSurface, double step, PlayerJumpApproach approach)
    {
        var contactedHeight = Math.Max(support, landingSurface);
        // The buffer and the ledge window count the posture's own time, so they hold at any frame rate and through a pause.
        if (_airborne)
        {
            _jumpBuffer -= step;
            _coyote -= step;
        }
        if (!_airborne && (_elevated ? contactedHeight < _feet - .001 : _cameraSupport - support > UnsupportedDrop))
        {
            // Retain the last absolute height when support ends at a ledge.
            _feet = _cameraSupport;
            _dropStartHeight = _feet;
            _elevated = false;
            _airborne = true;
            _verticalSpeed = 0;
            _cameraSupport = support;
            _coyote = CoyoteTime;
        }

        if (!_airborne) _cameraSupport = _elevated ? _feet : support;
        var canJump = Target == Kind.Standing && !_airborne && ceiling - _cameraSupport > .035;
        if (_jumpRequested && canJump && !PreparingJump && _prone + _sit + _crouch < .1) (_takeoff, _heldTime) = (0, 0);
        // The standing jump's rules, with the headroom measured from the falling feet.
        var ledgeTakeoff = LedgeJumpOpen && Target == Kind.Standing && ceiling - _feet > .035 && _prone + _sit + _crouch < .1;
        // In the ledge window a request launches at once from the falling feet, without the leg load: there is
        // nothing left to load against, and waiting would spend the window falling.
        if (_jumpRequested && ledgeTakeoff) LaunchJump(approach, _feet);
        // A press that arrived after the window's last frame is an air press like any other: it waits for the touchdown.
        else if (_jumpRequested && _airborne) _jumpBuffer = JumpBufferTime;
        _jumpRequested = false;
        if (PreparingJump)
        {
            // Legs still loading when the support left take off from the edge: the edge does not cancel the jump.
            if (ledgeTakeoff) LaunchJump(approach, _feet);
            else if (!canJump) _takeoff = -1;
            else
            {
                _takeoff += step;
                if (_jumpHeld && !_jumpReleased) _heldTime += step;
                if (_takeoff >= TakeoffDelay && (_jumpReleased || !_jumpHeld || _takeoff >= MaxChargeTime))
                    LaunchJump(approach, _cameraSupport);
            }
        }
        if (!_airborne) return;

        const double gravity = PlayerSegmentMass.Gravity;
        _feet += _verticalSpeed * step - .5 * gravity * step * step;
        _verticalSpeed -= gravity * step;
        if (_feet > ceiling && _verticalSpeed > 0)
        {
            _feet = ceiling;
            _verticalSpeed = 0;
        }
        if (_verticalSpeed > 0 || _feet > contactedHeight) return;
        Land(-_verticalSpeed);
        _feet = contactedHeight;
        _cameraSupport = contactedHeight;
        _elevated = contactedHeight > support;
        _airborne = false;
        // A press buffered in the air becomes a request; the next step applies the standing jump's rules to it.
        if (_jumpBuffer > 0) (_jumpRequested, _jumpReleased) = (true, false);
        _jumpBuffer = 0;
    }

    private static double Blend(double value, bool active, double response)
    {
        var target = active ? 1 : 0;
        var next = value + (target - value) * response;
        return Math.Abs(next - target) < .001 ? target : next;
    }
}
