namespace Ultima.Terrain;

internal sealed partial class PlayerMovement
{
    /// <summary>Added to a circle's label when it is a limb. The whole part stays the label.</summary>
    internal const double LimbMark = .5;
    /// <summary>Overlap, in metres, from which the player counts as inside a limb and not merely touching it.</summary>
    private const double LimbOverlap = .01;

    private static bool IsLimb(double label) => label - Math.Floor(label) > LimbMark / 2;

    // A saved position or a tree placed later can leave the player among branches, where the circles around would
    // block every way out. Only the trunk then blocks, until the player is clear of them.
    private bool InsideLimb(double x, double y, double z, double ground)
    {
        for (var i = 0; i < _colliders.Length; i += ColliderStride)
        {
            if (!IsLimb(_colliders[i + 5])) continue;
            var reach = _radius + _colliders[i + 2] - LimbOverlap;
            var offsetX = x - _colliders[i];
            var offsetZ = z - _colliders[i + 1];
            if (offsetX * offsetX + offsetZ * offsetZ >= reach * reach) continue;
            if (TouchesHeight(y, _colliders[i + 3], _colliders[i + 4]) && !CanStep(_colliders[i + 3], _colliders[i + 4], ground)) return true;
        }
        return false;
    }

    // A sweep only sees the limbs at the height of its start. When the ground rises or falls, a step can end inside a
    // limb that was out of reach before it, and from inside every limb lets the player through. Such a step slides
    // along one axis or is refused. A player who starts inside a limb still walks out.
    private (double X, double Z) ResolveMove(double x, double y, double z, double dx, double dz,
        double ground, TerrainVolumes volumes, bool hasTunnels)
    {
        var next = ResolveSolids(x, y, z, dx, dz, ground, volumes, hasTunnels);
        if (!EntersLimb(next.X, next.Z) || InsideLimb(x, y, z, ground)) return next;
        next = ResolveSolids(x, y, z, dx, 0, ground, volumes, hasTunnels);
        if (!EntersLimb(next.X, next.Z)) return next;
        next = ResolveSolids(x, y, z, 0, dz, ground, volumes, hasTunnels);
        return EntersLimb(next.X, next.Z) ? (x, z) : next;

        bool EntersLimb(double nextX, double nextZ)
        {
            if (!NearLimb(nextX, nextZ)) return false;
            var floor = volumes.Floor(nextX, nextZ, y, kneeHeight);
            if (_airborne) return InsideLimb(nextX, y, nextZ, floor);
            // The feet settle on the new ground over a few frames: neither height may be inside.
            return InsideLimb(nextX, y + floor - ground, nextZ, floor) || InsideLimb(nextX, floor + footGap, nextZ, floor);
        }
    }

    // Skips the ground lookup, the costly part, when no limb is over the point at any height.
    private bool NearLimb(double x, double z)
    {
        for (var i = 0; i < _colliders.Length; i += ColliderStride)
        {
            if (!IsLimb(_colliders[i + 5])) continue;
            var reach = _radius + _colliders[i + 2] - LimbOverlap;
            var offsetX = x - _colliders[i];
            var offsetZ = z - _colliders[i + 1];
            if (offsetX * offsetX + offsetZ * offsetZ < reach * reach) return true;
        }
        return false;
    }
}
