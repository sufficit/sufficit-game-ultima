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
}
