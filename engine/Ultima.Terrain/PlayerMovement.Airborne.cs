namespace Ultima.Terrain;

internal sealed partial class PlayerMovement
{
    private bool _airborne;
    // Last resolved ground velocity, then the conserved horizontal velocity during flight. Metres per second.
    private double _travelX, _travelZ;

    internal void SetAirborne(bool airborne)
    {
        if (_airborne == airborne) return;
        _airborne = airborne;
        PivotProgress = -1;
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
