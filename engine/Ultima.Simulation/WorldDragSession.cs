namespace Ultima.Terrain;

/// <summary>One load held by one player: the grip, the push and the sliding palms, from the first touch to the release.</summary>
internal sealed partial class WorldDragSession
{
    internal static readonly double[] Pose = [0, .38, -.40, -.43, .88, 0, .07, .44, 0, .12];

    private readonly double[] _impact = new double[5];
    private readonly double[] _result = new double[18];
    // Created once: a delegate made inside the step would reserve memory on every frame.
    private readonly Func<double, double, double> _floor;
    private TerrainSurface? _surface;
    private TerrainVolumes? _volumes;
    private double _bottom, _kneeHeight;
    private bool _tunnels;
    private double _mass, _capacity, _pushBlend, _initialGripYaw;
    private WorldDrag.Point? _palmGrip, _slideTarget;
    private WorldDrag.Point _localContact;
    private WorldSlidingPalmContact? _slidingPalms;

    internal WorldDragSession() => _floor = Floor;

    internal bool Active => _mass > 0;

    internal double[] Impact => _impact;

    internal bool TryBegin(double mass, double capacity, double objectX, double objectZ, double objectYaw,
        double playerX, double playerZ, double playerYaw, double contactX, double contactZ)
    {
        if (!WorldDrag.CanGrip(mass, capacity) ||
            !WorldDrag.CanReachContact(playerX - contactX, playerZ - contactZ)) return false;
        _initialGripYaw = playerYaw;
        _pulling = _stalled = false;
        _localContact = new WorldDrag.Point(contactX - objectX, contactZ - objectZ).Rotate(-objectYaw);
        (_mass, _capacity) = (mass, capacity);
        return true;
    }

    /// <summary>Releases the load. False when none was held.</summary>
    internal bool End()
    {
        if (!Active) return false;
        _slideTarget = null;
        _slidingPalms = null;
        _palmGrip = null;
        _mass = _pushBlend = 0;
        return true;
    }

    internal void Aim(double offsetX, double offsetZ, double yaw)
    {
        if (Active) _slideTarget = new WorldDrag.Point(offsetX, offsetZ).Rotate(-yaw);
    }

    internal void HoldPalms(WorldSlidingPalmContact palms)
    {
        if (Active) _slidingPalms = palms;
    }

    internal void GripAt(double x, double z)
    {
        if (Active) _palmGrip = new(x, z);
    }

    private double Floor(double x, double z) =>
        _tunnels ? _volumes!.Floor(x, z, _bottom, _kneeHeight) : _surface!.Height(x, z);

    /// <summary>Returns player delta X/Z, object base height, yaw facing the load, object delta X/Z and yaw delta, then torso, shoulder, elbow and finger angles in radians.</summary>
    internal double[] Move(PlayerMovement movement, PlayerPosture posture, TerrainSurface surface, TerrainVolumes volumes,
        TerrainPalette palette, double kneeHeight, double x, double y, double z, double objectX, double objectZ, double objectYaw,
        double halfX, double halfZ, double height, double bottom, double fx, double fz, double inputX, double inputZ,
        double delta, bool tunnels, ReadOnlySpan<double> obstacles)
    {
        Array.Clear(_result);
        Array.Clear(_impact);
        _effort = 0;
        (_surface, _volumes, _bottom, _kneeHeight, _tunnels) = (surface, volumes, bottom, kneeHeight, tunnels);
        _result[2] = bottom;
        var contact = _localContact.Rotate(objectYaw) + new WorldDrag.Point(objectX, objectZ);
        var awayX = x - contact.X;
        var awayZ = z - contact.Z;
        var length = double.Hypot(awayX, awayZ);
        var yaw = length < .01 ? _initialGripYaw : Math.Atan2(-awayX, -awayZ);
        _result[3] = yaw;
        if (!Active) return _result;
        if (length < .01) (awayX, awayZ) = Math.SinCos(yaw + Math.PI);
        else (awayX, awayZ) = (awayX / length, awayZ / length);
        var input = WorldDrag.GripInput(awayX, awayZ, fx, fz, inputX, inputZ);
        LookFrom(fx, fz);
        if (Math.Abs(input) >= .001) _pulling = input > 0;
        // Blend into a forward brace with extended arms and open fingers, including against a blocked load.
        _pushBlend += (Math.Max(0, -input) - _pushBlend) * (1 - Math.Exp(-12 * Math.Clamp(delta, 0, .1)));
        _result[7] = Pose[1] + .18 * _pushBlend;
        _result[8] = Pose[2] - .32 * _pushBlend;
        _result[9] = Pose[3] + .22 * _pushBlend;
        _result[10] = Pose[7] - .30 * _pushBlend;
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
            var feet = posture.FeetAt(y);
            if (Math.Abs(next.X) > halfX + .002 || Math.Abs(next.Z) > halfZ + .002 ||
                Math.Abs(Floor(x + step.X, z + step.Z) - Floor(x, z)) > .075 ||
                !movement.CanFollowGrip(x, feet, z, x + step.X, z + step.Z, Floor(x, z), volumes, tunnels) ||
                !_slidingPalms.TrySlide(localStep, _result.AsSpan(12)))
            {
                _slideTarget = null;
                // At the end of the face a push that is partly across the grip keeps moving the load.
                if (Math.Abs(input) < .3) return StopDragMove();
            }
            else
            {
                _localContact = next;
                _stalled = false;
                movement.CommitGripTravel(x, feet, z, step.X, step.Z, delta);
                _result[0] = step.X;
                _result[1] = step.Z;
                _result[11] = 1;
                return _result;
            }
        }
        if (Math.Abs(input) < .001) return StopDragMove();
        var pushing = input < 0;
        if (pushing) { awayX = -awayX; awayZ = -awayZ; input = -input; }

        double Support(double px, double pz) => WorldDrag.Support(px, pz, objectYaw, halfX, halfZ, _floor);
        var floor = Floor(objectX, objectZ);
        var previousSupport = Support(objectX, objectZ);
        var grade = (Support(objectX + awayX * WorldDrag.SlopeProbe, objectZ + awayZ * WorldDrag.SlopeProbe) - previousSupport) / WorldDrag.SlopeProbe;
        var center = new WorldDrag.Point(objectX, objectZ);
        var share = WorldDrag.WeightShare(contact - center, new(awayX, awayZ), halfX, halfZ);
        var speed = WorldDrag.Speed(_mass * share, _capacity, WorldDrag.Friction(palette.MaterialIndex(objectX, floor, objectZ)), grade);
        _stalled = !(speed > 0);
        _effort = 1 - speed / WorldDrag.TopSpeed;
        if (_stalled) return StopDragMove();

        var scale = movement.SpeedScale;
        movement.SpeedScale = Math.Min(scale, speed / movement.WalkingSpeed);
        var (nextX, nextZ, _, _) = movement.Advance(x, posture.FeetAt(y), z, yaw, awayX, awayZ, 0, input, 0, 0,
            false, delta, surface, volumes, tunnels, aimYaw: yaw);
        movement.SpeedScale = scale;
        var dx = nextX - x;
        var dz = nextZ - z;
        if (dx * awayX + dz * awayZ <= 0 || Math.Abs(dx * awayZ - dz * awayX) > .001) return StopDragMove();
        var nx = objectX + dx;
        var nz = objectZ + dz;
        var turn = 0d;
        var baseY = bottom + Support(nx, nz) - previousSupport;
        // Off the centre of weight the load turns as it goes. Without room to turn it moves straight or meets the obstacle.
        var swing = WorldDrag.Swing(center, new(x, z), contact, new(dx, dz), halfX, halfZ);
        var swungY = bottom + WorldDrag.Support(swing.Center.X, swing.Center.Z, objectYaw + swing.Turn, halfX, halfZ, _floor) - previousSupport;
        if (Math.Abs(swing.Turn) > 1e-7 && Math.Abs(swungY - bottom) <= .075 &&
            WorldDrag.ClearTurn(objectX, objectZ, objectYaw, swing.Center.X, swing.Center.Z, objectYaw + swing.Turn,
                swungY, swungY + height, halfX, halfZ, obstacles) &&
            movement.CanFollowGrip(x, posture.FeetAt(y), z, swing.Player.X, swing.Player.Z, Floor(x, z), volumes, tunnels))
        {
            (turn, baseY) = (swing.Turn, swungY);
            (dx, dz) = (swing.Player.X - x, swing.Player.Z - z);
            (nx, nz) = (swing.Center.X, swing.Center.Z);
        }
        else if (!WorldDrag.Clear(objectX, objectZ, nx, nz, baseY, baseY + height, objectYaw, halfX, halfZ, obstacles))
        {
            if (!pushing) return StopDragMove();
            var player = new WorldDrag.Point(x, z);
            var impact = WorldDrag.Pivot(new(objectX, objectZ), objectYaw, player, _palmGrip ?? contact,
                new(dx, dz), baseY, baseY + height, halfX, halfZ, obstacles);
            if (!impact.Hit) return StopDragMove();
            _impact[0] = 1;
            _impact[1] = impact.Contact.X;
            _impact[2] = baseY + height * .5;
            _impact[3] = impact.Contact.Z;
            turn = impact.Turn;
            if (turn == 0 || !movement.CanFollowGrip(x, posture.FeetAt(y), z, impact.Player.X, impact.Player.Z,
                Floor(x, z), volumes, tunnels)) return StopDragMove();
            (dx, dz) = (impact.Player.X - x, impact.Player.Z - z);
            (nx, nz) = (impact.Center.X, impact.Center.Z);
            baseY = bottom + WorldDrag.Support(nx, nz, objectYaw + turn, halfX, halfZ, _floor) - previousSupport;
            if (!WorldDrag.ClearTurn(objectX, objectZ, objectYaw, nx, nz, objectYaw + turn,
                baseY, baseY + height, halfX, halfZ, obstacles)) return StopDragMove();
        }
        if (!double.IsFinite(baseY) || Math.Abs(baseY - bottom) > .075) return StopDragMove();
        if (turn != 0) movement.CommitGripTravel(x, posture.FeetAt(y), z, dx, dz, delta);
        _result[0] = dx;
        _result[1] = dz;
        _result[2] = baseY;
        _result[3] = yaw + turn;
        _result[4] = nx - objectX;
        _result[5] = nz - objectZ;
        _result[6] = _impact[4] = turn;
        return _result;

        double[] StopDragMove()
        {
            movement.Stop();
            movement.CommitGripTravel(x, posture.FeetAt(y), z, 0, 0, delta);
            return _result;
        }
    }
}
