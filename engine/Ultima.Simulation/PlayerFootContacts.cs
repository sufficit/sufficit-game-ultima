namespace Ultima.Terrain;

// The sole keeps its world position and orientation during support.
internal sealed partial class PlayerFootContacts(double strideScale = 1, double widthScale = 1)
{
    internal const double StrideLength = 1.16;
    private const double ResumeDuration = 0.18;
    internal double Stride => StrideLength * strideScale * StrideMultiplier;
    internal double AimedStride => (StrideLength - .54 * Math.Abs(_travelLateral) + .26 * Math.Min(0, _travelForward)) * strideScale * StrideMultiplier;
    internal double StrideMultiplier { get; set; } = 1;

    // Natural gait stride relative to StrideLength. A slow shuffle keeps short
    // steps, the walking pace takes a full stride of about 0.8 body heights,
    // and the run extends it further. Pace and thresholds are metres per second.
    internal const double ShuffleStride = .94, WalkStride = 1.10, RunStride = 1.45;
    internal static double StrideMultiplierAt(double pace, double walkSpeed, double runSpeed) =>
        ShuffleStride + (WalkStride - ShuffleStride) * PlayerPose.SmoothStep(.5 * walkSpeed, walkSpeed, pace) +
        (RunStride - WalkStride) * PlayerPose.SmoothStep(walkSpeed, runSpeed, pace);

    private readonly Contact[] _feet = new Contact[2];
    private bool _ready, _moving, _aimed;
    private double _travelForward, _travelLateral;
    private double _x, _z, _yaw, _airborneBlend;

    internal void Reset()
    {
        _arrivalTime = 0;
        _landingPhase = null;
        _ready = false;
        _resting = _pivoting = false;
    }

    internal double Begin(double x, double z, double yaw, double distance, bool aimed = false)
    {
        var dx = x - _x;
        var dz = z - _z;
        var translation = double.Hypot(dx, dz);
        if (translation > distance + 0.02) Reset();
        var turned = _ready && !aimed ? Math.Abs(Math.IEEERemainder(yaw - _yaw, Math.Tau)) : 0;
        (_x, _z, _yaw, _aimed) = (x, z, yaw, aimed);
        (_travelForward, _travelLateral) = (0, 0);
        if (aimed && _ready && translation > 0.00001)
        {
            var (sin, cos) = Math.SinCos(yaw);
            _travelForward = (dx * sin + dz * cos) / translation;
            _travelLateral = (dx * cos - dz * sin) / translation;
        }
        var travelled = Math.Max(distance, turned * 0.28);
        _moving = travelled > 0.00001;
        return travelled;
    }

    // Metres the running body rises at the middle of a flight at the full running pace, and the
    // height added to both feet and the hips in the current frame.
    internal const double FlightHeight = .06;
    internal double Flight { get; private set; }

    // feet mantém os canais da marcha. extra contém deslocamento lateral e giro de cada sola.
    internal bool Apply(Span<double> feet, Span<double> extra, double phase, double spacing, double shoeOffset,
        double delta = 0, bool softSwing = false, double stanceShare = .5)
    {
        var (sin, cos) = Math.SinCos(_yaw);
        var span = 2 * stanceShare;
        // Running has a shorter support phase. Each sole opens slightly
        // outwards as it swings into its own landing orientation.
        var run = softSwing && !_aimed
            ? Math.Clamp((.5 - stanceShare) / (.5 - PlayerPose.RunStanceShare), 0, 1) : 0;
        Flight = 0;
        var resuming = _resting || _pivoting;
        _pivoting = false;
        if (!_moving)
        {
            ApplyStanding(feet, extra, spacing, shoeOffset, sin, cos, delta);
            return false;
        }

        _resting = false;
        if (resuming) _airborneBlend = 0;
        else if (!_ready) _airborneBlend = 1;
        _airborneBlend = Math.Min(1, _airborneBlend + delta / ResumeDuration);
        var gaitBlend = Smooth(_airborneBlend);
        for (var i = 0; i < 2; i++)
        {
            ref var contact = ref _feet[i];
            var offset = 4 * i;
            var side = i == 0 ? -spacing : spacing;
            var cycle = (phase / Math.PI + 0.5 + i) % 2;
            var swing = cycle > span;
            var (x, z) = _aimed ? AimStep(side, shoeOffset, feet[offset], sin, cos)
                : (_x + feet[offset + 2], _z + feet[offset + 3]);
            var yaw = _yaw + Math.CopySign(.105 * run, side);
            if (!_ready || resuming) contact.RecoveryLift = 0;
            if (resuming)
            {
                (contact.X, contact.Z, contact.Yaw) = (contact.Last.X, contact.Last.Z, contact.Last.Yaw);
                contact.ResumeLift = contact.Last.Lift;
                contact.ResumePitch = contact.Last.Pitch;
            }
            else if (!_ready || !swing && contact.Swing)
                (contact.X, contact.Z, contact.Yaw) = (x, z, yaw);

            if (swing)
            {
                var swingPhase = (cycle - span) / (2 - span);
                if (!_ready || resuming) contact.SwingStart = swingPhase;
                else if (!contact.Swing) contact.SwingStart = 0;
                var progress = (swingPhase - contact.SwingStart) / (1 - contact.SwingStart);
                var blend = SwingBlend(progress, softSwing);
                // Aterrissagem na ponta do próximo apoio, adiantada pela distância que ainda falta.
                var lead = (_aimed ? AimedStride : Stride) * (stanceShare / 2 + (1 - stanceShare) * (1 - swingPhase));
                // The natural gait lands closer under the hips (PlayerPose.HipLead).
                if (softSwing && !_aimed) lead -= PlayerPose.HipLead * Math.Clamp(strideScale, .75, 1.35);
                var (landingX, landingZ) = _aimed ? AimStep(side, shoeOffset, lead, sin, cos)
                    : (_x + side * cos + (shoeOffset + lead) * sin, _z - side * sin + (shoeOffset + lead) * cos);
                x = contact.X + (landingX - contact.X) * blend;
                z = contact.Z + (landingZ - contact.Z) * blend;
                yaw = contact.Yaw + Math.IEEERemainder(yaw - contact.Yaw, Math.Tau) * blend;
                if (run > 0)
                {
                    // The recovering shoe clears its supporting neighbour, then
                    // approaches the landing line tangentially at both ends.
                    var arc = Math.Sin(Math.PI * progress);
                    var outward = Math.CopySign(.022 * strideScale * run * arc * arc, side);
                    yaw += Math.CopySign(.07 * run * arc * arc, side);
                    x += outward * cos;
                    z -= outward * sin;
                }
            }
            else
            {
                (x, z, yaw) = (contact.X, contact.Z, contact.Yaw);
            }
            var wasSwinging = contact.Swing;
            contact.Swing = swing;

            contact.RecoveryLift = Math.Max(0, contact.RecoveryLift - delta * 0.6);
            var lift = feet[offset + 1] * gaitBlend + contact.ResumeLift * (1 - gaitBlend);
            var drive = feet[8 + i] * (_aimed ? _travelForward : 1);
            var pitch = drive * gaitBlend + contact.ResumePitch * (1 - gaitBlend);
            if (softSwing)
            {
                // A swing that follows a planted stance keeps the pitch of its heel-off.
                if (!swing || !wasSwinging || resuming || !_ready)
                    contact.Ankle = swing && !wasSwinging && !resuming && _ready ? PlayerAnkleSwing.From(contact.Last.Pitch) : default;
                if (swing)
                {
                    var (footSin, footCos) = Math.SinCos(yaw);
                    var velocity = delta > 0 && wasSwinging && !resuming && _ready
                        ? ((x - contact.Last.X) * footSin + (z - contact.Last.Z) * footCos) / delta : 0;
                    // Use the actual foot velocity and clearance, rather than filtering
                    // a swing angle independently of the ankle's moving pivot.
                    var reach = .163 * Math.Clamp(strideScale, .75, 1.35);
                    pitch = contact.Ankle.Advance(pitch, velocity, lift, reach, delta);
                }
                else if (lift == 0) pitch = 0;
            }
            if (contact.RecoveryLift > lift)
            {
                lift = contact.RecoveryLift;
                pitch = 1.5 * lift;
            }
            WriteFoot(feet, extra, i, side, shoeOffset, sin, cos, new(x, z, yaw, lift, pitch));
        }
        // Between running steps both feet are in the air: the body rises on a short arc and the feet
        // rise with it. The arc peaks in the middle of the flight and grows with the running share.
        var flight = stanceShare < .5 ? (phase / Math.PI + .5) % 1 : 0;
        if (flight > span && _ready && !resuming)
        {
            Flight = FlightHeight * (1 - span) / (1 - 2 * PlayerPose.RunStanceShare) * gaitBlend
                * Math.Sin(Math.PI * (flight - span) / (1 - span));
            feet[1] += Flight;
            feet[5] += Flight;
        }
        _ready = true;
        var crossed = KeepFeetApart(feet, extra, spacing, sin, cos, _feet[0].Swing ? 0 : 1);
        RememberFeet(feet, extra);
        // This reports a redirected step. The natural gait anticipates clearance as part of swing.
        return crossed;
    }

    private (double X, double Z) AimStep(double side, double shoeOffset, double lead, double sin, double cos)
    {
        var forward = shoeOffset + lead * _travelForward;
        var lateral = lead * _travelLateral;
        // Each foot keeps its lane. Lead with the outward foot in a sidestep.
        var width = side + Math.CopySign(Math.Clamp(lateral * Math.Sign(side), 0, .20), side);
        return (_x + width * cos + forward * sin, _z - width * sin + forward * cos);
    }

    private void WriteFoot(Span<double> feet, Span<double> extra, int foot, double side,
        double shoeOffset, double sin, double cos, Foot pose)
    {
        var offset = 4 * foot;
        var (footSin, footCos) = Math.SinCos(pose.Yaw);
        var dx = pose.X - _x;
        var dz = pose.Z - _z;
        var ankleX = dx - shoeOffset * footSin;
        var ankleZ = dz - shoeOffset * footCos;
        feet[offset] = ankleX * sin + ankleZ * cos;
        feet[offset + 1] = pose.Lift;
        feet[offset + 2] = dx;
        feet[offset + 3] = dz;
        feet[8 + foot] = pose.Pitch;
        extra[foot] = ankleX * cos - ankleZ * sin - side;
        extra[2 + foot] = Math.IEEERemainder(pose.Yaw - _yaw, Math.Tau);
    }

    internal void RememberFeet(Span<double> feet, Span<double> extra)
    {
        _feet[0].Last = new(_x + feet[2], _z + feet[3], _yaw + extra[2], feet[1], feet[8]);
        _feet[1].Last = new(_x + feet[6], _z + feet[7], _yaw + extra[3], feet[5], feet[9]);
    }

    private bool KeepFeetApart(Span<double> feet, Span<double> extra, double spacing,
        double sin, double cos, int foot)
    {
        var ankleGap = 2 * spacing + extra[1] - extra[0];
        var shoeGap = (feet[6] - feet[2]) * cos - (feet[7] - feet[3]) * sin;
        var correction = Math.Max(0.14 * widthScale - ankleGap, (ShoeWidth(extra[2]) + ShoeWidth(extra[3])) * widthScale - shoeGap);
        if (correction <= 0) return false;

        // Preserva a sola em apoio e desvia a que estiver avançando.
        var lateral = foot == 0 ? -correction : correction;
        var offset = 4 * foot;
        var dx = lateral * cos;
        var dz = -lateral * sin;
        feet[offset + 2] += dx;
        feet[offset + 3] += dz;
        extra[foot] += lateral;
        ref var contact = ref _feet[foot];
        if (_moving && !_pivoting && !contact.Swing)
        {
            contact.X += dx;
            contact.Z += dz;
        }
        if (_moving && !_pivoting && correction > 0.012)
        {
            const double lift = 0.085;
            if (!contact.Swing) contact.RecoveryLift = lift;
            feet[offset + 1] = Math.Max(feet[offset + 1], lift);
            if (feet[8 + foot] == 0) feet[8 + foot] = 1.5 * lift;
        }
        return _moving && correction > 0.025;
    }

    // Projeção lateral da sola elipsoidal.
    private static double ShoeWidth(double relativeYaw)
    {
        var (sin, cos) = Math.SinCos(relativeYaw);
        return double.Hypot(0.086 * cos, 0.163 * sin);
    }

    // The natural swing lifts with the square of its arc, so its sole stays within 2 mm of the
    // ground for about 5 % of the swing at each end. Its travel waits briefly, accelerates over
    // a longer window and ends just before touchdown, so that sole does not slide.
    private const double SoftTakeoffHold = .01, SoftTouchdownHold = .025;

    private static double SwingBlend(double progress, bool softSwing)
    {
        if (softSwing)
            progress = Math.Clamp((progress - SoftTakeoffHold) / (1 - SoftTakeoffHold - SoftTouchdownHold), 0, 1);
        var takeoff = softSwing ? .16 : .05;
        var touchdown = softSwing ? .22 : .15;
        var area = 1 - (takeoff + touchdown) / 2;
        if (progress < takeoff) return progress * progress / (2 * takeoff * area);
        if (progress <= 1 - touchdown) return (progress - takeoff / 2) / area;
        var remaining = 1 - progress;
        return 1 - remaining * remaining / (2 * touchdown * area);
    }

    private readonly record struct Foot(double X, double Z, double Yaw, double Lift, double Pitch);

    private struct Contact
    {
        internal double X, Z, Yaw, SwingStart, RecoveryLift, ResumeLift, ResumePitch;
        internal Foot Last, RestStart;
        internal PlayerAnkleSwing Ankle;
        internal bool Swing;
    }
}
