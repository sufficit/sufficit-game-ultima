namespace Ultima.Terrain;

internal sealed partial class PlayerMovement(double height, double kneeHeight, double footGap, PlayerCharacterSpace? characters = null, double radius = .25)
{
    internal const double WalkSpeed = 3.5;
    internal const double RunSpeed = 6.5;
    internal bool NaturalGait { get; set; }
    internal double SpeedScale { get; set; } = 1;
    internal double CarryEffort { get; set; }
    // Metres per second. The dressed avatar's walking pace is paired with
    // PlayerFootContacts.WalkStride so the cadence stays near 150 steps per minute.
    internal const double NaturalWalkSpeed = 1.75;
    internal double WalkingSpeed => NaturalGait ? NaturalWalkSpeed : WalkSpeed;
    internal double RunningSpeed => NaturalGait ? 4.15 : RunSpeed;
    private readonly double _radius = radius;
    private readonly double _standingHeight = height;
    private const double Deadzone = 0.18;
    internal const int ColliderStride = 6;
    private double[] _colliders = [];
    private double _speed, _directionX, _directionZ;
    // Current travel speed in metres per second.
    internal double Speed => _airborne ? double.Hypot(_travelX, _travelZ) : _speed;
    private double _stumble, _strength, _balanceImpact;
    private const double RecoveryTime = 0.48;
    // Seconds for a planted reversal. The foot sequence is driven by progress, not by time.
    internal const double PivotDuration = 0.32;
    private const double PivotThreshold = 2.2;
    internal double PivotProgress { get; private set; } = -1;
    internal double PivotStart { get; private set; }
    internal double PivotTurn { get; private set; }

    internal void Trip(double strength)
    {
        // Um impacto corporal tem prioridade sobre a recuperação de um passo curto.
        if (_stumble > 0 && !(strength < 0 && _strength > 0)) return;
        _stumble = RecoveryTime;
        _strength = strength;
        _balanceImpact = strength * .38;
        _speed *= 0.45;
    }

    internal void TripOnFootContact(double shortening)
    {
        if (_speed > 2.4 && shortening > 0.12) Trip(0.7);
    }

    internal double Recover(double delta)
    {
        _stumble = Math.Max(0, _stumble - delta);
        var t = 1 - _stumble / RecoveryTime;
        return _stumble > 0 ? Math.Sin(Math.PI * t) * _strength : 0;
    }

    internal void ResetRecovery() => (_stumble, _balanceImpact) = (0, 0);

    internal double TakeBalanceImpact()
    {
        var impact = _balanceImpact;
        _balanceImpact = 0;
        return impact;
    }

    internal void BrakeForBalance() => _speed *= .65;

    internal void SetColliders(double[] values) => _colliders = values;
    internal void Stop()
    {
        _speed = 0;
        TurnLean = 0;
        if (!_airborne) (_travelX, _travelZ) = (0, 0);
        PivotProgress = -1;
    }

    internal static (double X, double Y) Stick(double x, double y)
    {
        var magnitude = double.Hypot(x, y);
        if (magnitude < Deadzone) return (0, 0);
        var scale = Math.Min(1, (magnitude - Deadzone) / (1 - Deadzone));
        return (x / magnitude * scale, y / magnitude * scale);
    }

    internal bool CanStep(double minY, double maxY, double ground)
        => maxY > ground && maxY - ground <= kneeHeight && minY <= ground + 0.10;

    internal (double X, double Z, double Yaw, double Distance) Advance(
        double x, double y, double z, double facing, double forwardX, double forwardZ,
        double keyX, double keyZ, double analogX, double analogZ, bool sprint, double delta,
        TerrainSurface surface, TerrainVolumes volumes, bool hasTunnels, double aimYaw = double.NaN)
    {
        var inputX = keyX + analogX;
        var inputZ = keyZ + analogZ;
        var magnitude = Math.Min(1, double.Hypot(inputX, inputZ));
        double headingX = 0, headingZ = 0;
        if (magnitude > 0)
        {
            headingX = forwardX * inputZ + forwardZ * inputX;
            headingZ = forwardZ * inputZ - forwardX * inputX;
            var length = double.Hypot(headingX, headingZ);
            if (length == 0) length = 1;
            (headingX, headingZ) = (headingX / length, headingZ / length);
        }
        var aiming = double.IsFinite(aimYaw);
        if (_airborne)
        {
            var airborneYaw = aiming ? aimYaw : magnitude > 0 ? Math.Atan2(headingX, headingZ) : double.NaN;
            return AdvanceAirborne(x, y, z, airborneYaw, delta, surface, volumes, hasTunnels);
        }
        if (SpeedScale == 0)
        {
            Stop();
            return (x, z, aimYaw, 0);
        }

        if (aiming || PivotProgress >= 1) PivotProgress = -1;
        if (!aiming && PivotProgress < 0 && magnitude > 0)
        {
            var turn = Math.IEEERemainder(Math.Atan2(headingX, headingZ) - facing, Math.Tau);
            if (Math.Abs(turn) >= PivotThreshold)
            {
                (PivotProgress, PivotStart, PivotTurn) = (0, facing, turn);
                _speed = 0;
            }
        }

        var pivoting = PivotProgress >= 0;
        if (magnitude > 0) Steer(headingX, headingZ, delta, snap: aiming || pivoting);
        var targetSpeed = TargetSpeed(magnitude, double.Hypot(analogX, analogZ), sprint);
        var yaw = aimYaw;
        if (pivoting)
        {
            PivotProgress = Math.Min(1, PivotProgress + delta / PivotDuration);
            yaw = PivotYaw(PivotStart, PivotTurn, PivotProgress);
            // Só transfere peso na direção em que o quadril já pode sustentar a passada.
            var desired = Math.Atan2(_directionX, _directionZ);
            var intention = Math.Max(0, Math.Cos(desired - (PivotStart + PivotTurn)));
            targetSpeed *= TurnTravelScale(desired - yaw) * intention;
        }
        var braking = NaturalGait ? 13 : 26;
        var accelerating = NaturalGait ? 10 : 22;
        _speed += Math.Clamp(targetSpeed - _speed, -braking * delta, accelerating * delta);
        var speed = pivoting ? Math.Min(_speed, targetSpeed) : _speed;
        if (speed <= 0)
        {
            SetGroundTravel(0, 0, delta, freeTurn: false);
            return (x, z, yaw, 0);
        }

        var ground = hasTunnels ? volumes.Floor(x, z, y, kneeHeight) : surface.Height(x, z);
        var stepping = y - footGap > ground + 0.015;
        var distance = (stepping ? Math.Min(2.8, speed) : speed) * delta;
        var (nextX, nextZ) = Resolve(_directionX * distance, _directionZ * distance);
        var actualX = nextX - x;
        var actualZ = nextZ - z;
        var travelled = double.Hypot(actualX, actualZ);
        if (!pivoting && !aiming)
        {
            yaw = travelled > 0.001 ? Math.Atan2(actualX, actualZ) : Math.Atan2(_directionX, _directionZ);
            var scale = TurnTravelScale(yaw - facing);
            if (scale < 0.999 && travelled > 0)
            {
                // Revalida a direção percorrível depois de reduzir o trecho na curva.
                (nextX, nextZ) = Resolve(actualX * scale, actualZ * scale);
                travelled = double.Hypot(nextX - x, nextZ - z);
            }
        }
        (nextX, nextZ, travelled) = ResolveCharacters(x, y, z, nextX, nextZ, travelled, delta, ground, volumes, hasTunnels);
        if (delta > 0) SetGroundTravel((nextX - x) / delta, (nextZ - z) / delta, delta, !aiming && !pivoting);
        return (nextX, nextZ, yaw, travelled);

        (double X, double Z) Resolve(double dx, double dz)
            => ResolveMove(x, y, z, dx, dz, ground, volumes, hasTunnels);
    }

    private (double X, double Z, double Distance) ResolveCharacters(double x, double y, double z,
        double nextX, double nextZ, double travelled, double delta, double ground, TerrainVolumes volumes, bool hasTunnels)
    {
        if (characters is not null)
        {
            var permitted = characters.Move(PlayerCharacterSpace.Player, x, y, z, nextX, nextZ);
            (nextX, nextZ) = (permitted.X, permitted.Z);
            if (permitted.Blocked && (nextX != x || nextZ != z))
            {
                // O ponto interrompido pode estar no segmento que contornou um obstáculo.
                (nextX, nextZ) = ResolveMove(x, y, z, nextX - x, nextZ - z, ground, volumes, hasTunnels);
                var validated = characters.Move(PlayerCharacterSpace.Player, x, y, z, nextX, nextZ);
                (nextX, nextZ) = (validated.X, validated.Z);
            }
            var actualDistance = double.Hypot(nextX - x, nextZ - z);
            if (permitted.Blocked && delta > 0 && (travelled - actualDistance) / delta > 1.8) Trip(-1);
            travelled = actualDistance;
            characters.Set(PlayerCharacterSpace.Player, nextX, y, nextZ);
        }

        return (nextX, nextZ, travelled);
    }

    internal static double PivotYaw(double start, double turn, double progress)
        => start + turn * progress * progress * (3 - 2 * progress);

    internal static double TurnTravelScale(double difference)
    {
        // Steering keeps the heading close to the body, so this only moderates
        // the first strides after a standing turn or a blocked slide.
        var alignment = Math.Max(0, Math.Cos(difference));
        return alignment * alignment;
    }

    private (double X, double Z) ResolveSolids(double x, double y, double z, double dx, double dz,
        double ground, TerrainVolumes volumes, bool hasTunnels)
    {
        var (nextX, nextZ) = Sweep(x, y, z, dx, dz, ground);
        if (!hasTunnels || PassesVolume(volumes, x, z, nextX, nextZ, y, ground)) return (nextX, nextZ);
        if (PassesVolume(volumes, x, z, nextX, z, y, ground)) return (nextX, z);
        return PassesVolume(volumes, x, z, x, nextZ, y, ground) ? (x, nextZ) : (x, z);
    }

    internal (double X, double Z) Sweep(double x, double y, double z, double dx, double dz, double ground)
    {
        var insideLimb = InsideLimb(x, y, z, ground);
        for (var pass = 0; pass < 3; pass++)
        {
            dx = Math.Clamp(x + dx, _minX, _maxX) - x;
            dz = Math.Clamp(z + dz, _minZ, _maxZ) - z;
            var lengthSquared = dx * dx + dz * dz;
            if (lengthSquared < 1e-10) break;
            var hit = FirstContact(x, y, z, dx, dz, lengthSquared, ground, insideLimb);
            if (hit is not { } contact) return (x + dx, z + dz);

            var t = Math.Max(0, contact.Time - 0.001 / Math.Sqrt(lengthSquared));
            x += dx * t;
            z += dz * t;
            var inward = dx * contact.X + dz * contact.Z;
            dx = (dx - inward * contact.X) * (1 - contact.Time);
            dz = (dz - inward * contact.Z) * (1 - contact.Time);
        }
        return (x, z);
    }

    private (double Time, double X, double Z)? FirstContact(double x, double y, double z,
        double dx, double dz, double lengthSquared, double ground, bool insideLimb)
    {
        (double Time, double X, double Z)? hit = null;
        var best = 1.0;
        var distance = Math.Sqrt(lengthSquared);
        for (var i = 0; i < _colliders.Length; i += ColliderStride)
        {
            if (insideLimb && IsLimb(_colliders[i + 5])) continue;
            var minY = _colliders[i + 3];
            var maxY = _colliders[i + 4];
            if (!TouchesHeight(y, minY, maxY) || CanStep(minY, maxY, ground)) continue;
            var offsetX = x - _colliders[i];
            var offsetZ = z - _colliders[i + 1];
            var radius = _radius + _colliders[i + 2];
            var reach = distance + radius;
            if (Math.Abs(offsetX) > reach || Math.Abs(offsetZ) > reach) continue;
            var toward = offsetX * dx + offsetZ * dz;
            if (toward >= 0) continue;
            var gap = offsetX * offsetX + offsetZ * offsetZ - radius * radius;
            var discriminant = toward * toward - lengthSquared * gap;
            if (discriminant <= 0) continue;
            var t = gap <= 0 ? 0 : (-toward - Math.Sqrt(discriminant)) / lengthSquared;
            if (t >= best) continue;
            var nx = offsetX + dx * t;
            var nz = offsetZ + dz * t;
            var normalLength = double.Hypot(nx, nz);
            hit = (t, nx / normalLength, nz / normalLength);
            best = t;
        }
        return FirstBoxContact(x, y, z, dx, dz, ground, best) ?? hit;
    }

    internal int NearbyObstacle(double x, double y, double z)
    {
        var best = 1.15;
        var index = -1;
        for (var i = 0; i < _colliders.Length; i += ColliderStride)
        {
            if (!TouchesHeight(y, _colliders[i + 3], _colliders[i + 4])) continue;
            var dx = x - _colliders[i];
            var dz = z - _colliders[i + 1];
            var radius = _colliders[i + 2];
            if (Math.Abs(dx) > best + radius || Math.Abs(dz) > best + radius) continue;
            var distance = double.Hypot(dx, dz) - radius;
            if (distance >= best) continue;
            best = distance;
            index = (int)_colliders[i + 5];
        }
        return index;
    }

    private bool TouchesHeight(double y, double minY, double maxY) => y + _standingHeight > minY && y < maxY;

    private bool PassesVolume(TerrainVolumes volumes, double x, double z, double nextX, double nextZ,
        double y, double originalFloor)
    {
        if (!volumes.Near(nextX, nextZ) && !volumes.Near(x, z)) return true;
        var floor = volumes.Floor(nextX, nextZ, y, kneeHeight);
        if (floor - originalFloor > kneeHeight) return false;
        var dx = nextX - x;
        var dz = nextZ - z;
        var length = double.Hypot(dx, dz);
        if (length < 1e-5) return true;
        var head = floor + _standingHeight - 0.10;
        var sideX = -dz * _radius / length;
        var sideZ = dx * _radius / length;
        return !volumes.Blocks(nextX, head, nextZ, 0.06) &&
            !volumes.Blocks(nextX + sideX, head, nextZ + sideZ, 0.03) &&
            !volumes.Blocks(nextX - sideX, head, nextZ - sideZ, 0.03);
    }
}
