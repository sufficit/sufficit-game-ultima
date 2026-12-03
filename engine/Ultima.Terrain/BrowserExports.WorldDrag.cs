using System.Runtime.InteropServices.JavaScript;

namespace Ultima.Terrain;

internal static partial class BrowserExports
{
    private static double _dragMass, _dragCapacity, _pushBlend;
    private static WorldDrag.Point? _palmGrip;
    private static WorldDrag.Point _localContact;
    private static WorldDrag.Point? _slideTarget;
    private static double _initialGripYaw;

    [JSExport]
    internal static void AimGardenGrip(double offsetX, double offsetZ, double yaw)
    {
        if (DragActive) _slideTarget = new WorldDrag.Point(offsetX, offsetZ).Rotate(-yaw);
    }
    private static WorldSlidingPalmContact? _slidingPalms;
    private static readonly double[] ImpactDebug = new double[5];
    [JSExport]
    internal static double[] GardenDragImpact() => ImpactDebug;
    private static bool DragActive => _dragMass > 0;
    private static readonly double[] DragResult = new double[18];
    private static readonly double[] DragPose = [0, .38, -.40, -.43, .88, 0, .07, .44, 0, .12];

    [JSExport]
    internal static double[] GardenDragPose() => DragPose;

    [JSExport]
    internal static bool CanReachGardenContact(double dx, double dz) => WorldDrag.CanReachContact(dx, dz);

    [JSExport]
    internal static bool BeginGardenDrag(double mass, double objectX, double objectZ, double objectYaw,
        double playerX, double playerZ, double playerYaw, double contactX, double contactZ)
    {
        var capacity = CarryCapacity();
        if (Carry.Active || !WorldDrag.CanGrip(mass, capacity) ||
            !WorldDrag.CanReachContact(playerX - contactX, playerZ - contactZ)) return false;
        _initialGripYaw = playerYaw;
        _localContact = new WorldDrag.Point(contactX - objectX, contactZ - objectZ).Rotate(-objectYaw);
        (_dragMass, _dragCapacity) = (mass, capacity);
        _posture.CancelJumpInput();
        _movement.Stop();
        AuthoredLayers.Gestures.Reset();
        return true;
    }

    private static void EndGardenDrag()
    {
        if (!DragActive) return;
        _slideTarget = null;
        _slidingPalms = null;
        _palmGrip = null;
        _dragMass = _pushBlend = 0;
        _movement.Stop();
    }

    /// <summary>Returns player delta X/Z, object base height, yaw facing the load, object delta X/Z and yaw delta, then torso, shoulder, elbow and finger angles in radians.</summary>
    [JSExport]
    internal static double[] MoveGardenDrag(double x, double y, double z, double objectX, double objectZ, double objectYaw,
        double halfX, double halfZ, double height, double bottom, double fx, double fz, double inputX, double inputZ,
        double delta, bool tunnels, double[] obstacles)
    {
        Array.Clear(DragResult);
        Array.Clear(ImpactDebug);
        DragResult[2] = bottom;
        var contact = _localContact.Rotate(objectYaw) + new WorldDrag.Point(objectX, objectZ);
        var awayX = x - contact.X;
        var awayZ = z - contact.Z;
        var length = double.Hypot(awayX, awayZ);
        var yaw = length < .01 ? _initialGripYaw : Math.Atan2(-awayX, -awayZ);
        DragResult[3] = yaw;
        if (!DragActive) return DragResult;
        if (length < .01) (awayX, awayZ) = Math.SinCos(yaw + Math.PI);
        else (awayX, awayZ) = (awayX / length, awayZ / length);
        (fx, fz) = PlayerForward(fx, fz);
        var input = WorldDrag.GripInput(awayX, awayZ, fx, fz, inputX, inputZ);
        // Blend into a forward brace with extended arms and open fingers, including against a blocked load.
        _pushBlend += (Math.Max(0, -input) - _pushBlend) * (1 - Math.Exp(-12 * Math.Clamp(delta, 0, .1)));
        DragResult[7] = DragPose[1] + .18 * _pushBlend;
        DragResult[8] = DragPose[2] - .32 * _pushBlend;
        DragResult[9] = DragPose[3] + .22 * _pushBlend;
        DragResult[10] = DragPose[7] - .30 * _pushBlend;
        // Walk along the held face when the input is mainly across the grip.
        var lateral = WorldDrag.GripInput(-awayZ, awayX, fx, fz, inputX, inputZ);
        if (inputX != 0 || inputZ != 0) _slideTarget = null;
        if (_slideTarget is { } goal)
        {
            var remaining = (goal - _localContact).Rotate(objectYaw);
            var along = remaining.Z * awayX - remaining.X * awayZ;
            if (Math.Abs(along) <= .003) _slideTarget = null;
            else lateral = Math.Clamp(along / Math.Max(.001, .65 * Math.Clamp(delta, 0, .1)), -1, 1);
        }
        if (Math.Abs(lateral) > Math.Max(.08, Math.Abs(input)) && _slidingPalms is not null)
        {
            var step = new WorldDrag.Point(-awayZ, awayX) * (lateral * .65 * Math.Clamp(delta, 0, .1));
            var localStep = step.Rotate(-objectYaw);
            var next = _localContact + localStep;
            var feet = _posture.FeetAt(y);
            if (Math.Abs(next.X) > halfX + .002 || Math.Abs(next.Z) > halfZ + .002 ||
                Math.Abs(Floor(x + step.X, z + step.Z) - Floor(x, z)) > .075 ||
                !_movement.CanFollowGrip(x, feet, z, x + step.X, z + step.Z, Floor(x, z), _volumes, tunnels) ||
                !_slidingPalms.TrySlide(localStep, DragResult.AsSpan(12)))
            {
                _slideTarget = null;
                return StopDragMove();
            }
            _localContact = next;
            _movement.CommitGripTravel(x, feet, z, step.X, step.Z, delta);
            DragResult[0] = step.X;
            DragResult[1] = step.Z;
            DragResult[11] = 1;
            return DragResult;
        }
        if (Math.Abs(input) < .001) return StopDragMove();
        var pushing = input < 0;
        if (pushing) { awayX = -awayX; awayZ = -awayZ; input = -input; }

        double Floor(double px, double pz) => tunnels ? _volumes.Floor(px, pz, bottom, _kneeHeight) : _surface.Height(px, pz);
        double Support(double px, double pz) => WorldDrag.Support(px, pz, objectYaw, halfX, halfZ, Floor);
        var floor = Floor(objectX, objectZ);
        var previousSupport = Support(objectX, objectZ);
        var grade = (Support(objectX + awayX * WorldDrag.SlopeProbe, objectZ + awayZ * WorldDrag.SlopeProbe) - previousSupport) / WorldDrag.SlopeProbe;
        var speed = WorldDrag.Speed(_dragMass, _dragCapacity, WorldDrag.Friction(_palette.MaterialIndex(objectX, floor, objectZ)), grade);
        if (!(speed > 0)) return StopDragMove();

        var scale = _movement.SpeedScale;
        _movement.SpeedScale = Math.Min(scale, speed / _movement.WalkingSpeed);
        var (nextX, nextZ, _, _) = _movement.Advance(x, _posture.FeetAt(y), z, yaw, awayX, awayZ, 0, input, 0, 0,
            false, delta, _surface, _volumes, tunnels, aimYaw: yaw);
        _movement.SpeedScale = scale;
        var dx = nextX - x;
        var dz = nextZ - z;
        if (dx * awayX + dz * awayZ <= 0 || Math.Abs(dx * awayZ - dz * awayX) > .001) return StopDragMove();
        var nx = objectX + dx;
        var nz = objectZ + dz;
        var turn = 0d;
        var baseY = bottom + Support(nx, nz) - previousSupport;
        if (!WorldDrag.Clear(objectX, objectZ, nx, nz, baseY, baseY + height, objectYaw, halfX, halfZ, obstacles))
        {
            if (!pushing) return StopDragMove();
            var player = new WorldDrag.Point(x, z);
            var impact = WorldDrag.Pivot(new(objectX, objectZ), objectYaw, player, _palmGrip ?? contact,
                new(dx, dz), baseY, baseY + height, halfX, halfZ, obstacles);
            if (!impact.Hit) return StopDragMove();
            ImpactDebug[0] = 1;
            ImpactDebug[1] = impact.Contact.X;
            ImpactDebug[2] = baseY + height * .5;
            ImpactDebug[3] = impact.Contact.Z;
            turn = impact.Turn;
            if (turn == 0 || !_movement.CanFollowGrip(x, _posture.FeetAt(y), z, impact.Player.X, impact.Player.Z,
                Floor(x, z), _volumes, tunnels)) return StopDragMove();
            (dx, dz) = (impact.Player.X - x, impact.Player.Z - z);
            (nx, nz) = (impact.Center.X, impact.Center.Z);
            baseY = bottom + WorldDrag.Support(nx, nz, objectYaw + turn, halfX, halfZ, Floor) - previousSupport;
            if (!WorldDrag.ClearTurn(objectX, objectZ, objectYaw, nx, nz, objectYaw + turn,
                baseY, baseY + height, halfX, halfZ, obstacles)) return StopDragMove();
        }
        if (!double.IsFinite(baseY) || Math.Abs(baseY - bottom) > .075) return StopDragMove();
        if (turn != 0) _movement.CommitGripTravel(x, _posture.FeetAt(y), z, dx, dz, delta);
        DragResult[0] = dx;
        DragResult[1] = dz;
        DragResult[2] = baseY;
        DragResult[3] = yaw + turn;
        DragResult[4] = nx - objectX;
        DragResult[5] = nz - objectZ;
        DragResult[6] = ImpactDebug[4] = turn;
        return DragResult;

        double[] StopDragMove()
        {
            _movement.Stop();
            _movement.CommitGripTravel(x, _posture.FeetAt(y), z, 0, 0, delta);
            return DragResult;
        }
    }
}
