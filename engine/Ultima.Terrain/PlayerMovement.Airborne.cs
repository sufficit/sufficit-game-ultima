namespace Ultima.Terrain;

internal sealed partial class PlayerMovement
{
    private bool _airborne;
    // Last resolved ground velocity, then the conserved horizontal velocity during flight. Metres per second.
    private double _travelX, _travelZ;

    internal PlayerJumpApproach JumpApproach(double x, double z, double support, bool elevated,
        TerrainSurface surface, TerrainVolumes volumes, bool hasTunnels)
    {
        var speed = _airborne ? 0 : double.Hypot(_travelX, _travelZ);
        if (speed < .05) return default;
        if (elevated) return new(speed, 0);

        var height = Ground(x, z);
        // A solid object under the feet can supply a level push even when the terrain below slopes.
        if (Math.Abs(height + footGap - support) > .08) return new(speed, 0);

        var offset = PlayerJumpApproach.ProbeDistance / speed;
        var trailing = Ground(x - _travelX * offset, z - _travelZ * offset);
        return new(speed, PlayerJumpApproach.MeasureGrade(height, trailing));

        double Ground(double px, double pz) =>
            hasTunnels ? volumes.Floor(px, pz, support, kneeHeight) : surface.Height(px, pz);
    }

    // Approach of the jump that leaves a ledge: the ground travel the flight kept, on level ground. The slope
    // probe would now sample the floor below the edge the feet have just left.
    internal PlayerJumpApproach LedgeJumpApproach()
    {
        var speed = double.Hypot(_travelX, _travelZ);
        return speed < .05 ? default : new(speed, 0);
    }

    internal void SetAirborne(bool airborne)
    {
        if (_airborne == airborne) return;
        _airborne = airborne;
        PivotProgress = -1;
        TurnLean = 0;
        if (airborne) return;

        _speed = double.Hypot(_travelX, _travelZ);
        (_directionX, _directionZ) = _speed > 0 ? (_travelX / _speed, _travelZ / _speed) : (0, 0);
    }

    internal void ResetAirborne()
    {
        _airborne = false;
        Stop();
    }

    private (double X, double Z, double Yaw, double Distance) AdvanceAirborne(double x, double y, double z,
        double yaw, double delta, TerrainSurface surface, TerrainVolumes volumes, bool hasTunnels)
    {
        if (delta <= 0 || (_travelX == 0 && _travelZ == 0)) return (x, z, yaw, 0);

        var dx = _travelX * delta;
        var dz = _travelZ * delta;
        var ground = hasTunnels ? volumes.Floor(x, z, y, kneeHeight) : surface.Height(x, z);
        var (nextX, nextZ) = ResolveMove(x, y, z, dx, dz, ground, volumes, hasTunnels);
        var travelled = double.Hypot(nextX - x, nextZ - z);
        (nextX, nextZ, travelled) = ResolveCharacters(x, y, z, nextX, nextZ, travelled, delta, ground, volumes, hasTunnels);
        // A blocked path can move to the point of contact, but stored momentum must not
        // restart the avatar after clearing the collider vertically.
        if (double.Hypot(nextX - x - dx, nextZ - z - dz) > 1e-7)
            (_travelX, _travelZ) = (0, 0);

        return (nextX, nextZ, yaw, travelled);
    }
}
