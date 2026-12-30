using System.Numerics;
using System.Runtime.InteropServices;

namespace Ultima.Terrain;

/// <summary>
/// Everything that stands in the garden: scattered copies, objects placed on the map and the roofs of excavations.
/// It decides when the player's collision must be built again, and builds it. It uses no renderer type; a view says
/// what changed and draws the lists.
/// </summary>
internal sealed class WorldGardenObjects<TSet> where TSet : WorldScatterSet
{
    private bool _changed = true;
    private PlayerMovement? _movement;

    internal WorldScatters<TSet> Scatters { get; } = new();
    internal WorldPlacedObjects Placed { get; } = new();
    internal WorldCarveRoofs Roofs { get; } = new();

    /// <summary>What blocks the player and the camera, as of the last <see cref="Block"/>.</summary>
    internal PlayerObstacles Obstacles { get; } = new();

    /// <summary>Records that an object came, left, moved or was taken.</summary>
    internal void Touch() => _changed = true;

    /// <summary>
    /// Stands an object of the map in the garden: on the ground, unless it has a height of its own, blocking from now
    /// on, unless it was collected.
    /// </summary>
    internal void Place(string uid, WorldPlacedObject placed, Func<double, double, double> height)
    {
        placed.Shown = !Scatters.Collected.Contains("placed:" + uid);
        placed.Ground(height);
        Placed.Set(uid, placed);
        Touch();
    }

    /// <summary>Whether the player's collision is out of date. A new body starts without the garden's blockers.</summary>
    internal bool IsStale(PlayerSession player) => _changed || !ReferenceEquals(_movement, player.Movement);

    /// <summary>Builds the player's collision again, without the copy being carried (-1 for none).</summary>
    internal void Block(PlayerSession player, TSet? carriedSet = null, int carried = -1)
    {
        _changed = false;
        _movement = player.Movement;
        Obstacles.Clear();
        Scatters.AddTo(Obstacles, carriedSet, carried);
        Placed.AddTo(Obstacles);
        Roofs.AddTo(Obstacles);
        player.Movement.SetColliders(Obstacles.Colliders);
        player.StepSurfaces.Set(Obstacles.Steps);
    }

    // The largest garden object is well inside this margin.
    private const double SolidMargin = 8;
    private readonly List<double> _solids = [];

    /// <summary>
    /// World bounds (engine x, z and height ranges, six values each) of the solid objects touching a rectangle, without
    /// the copy being carried (-1 for none). The next call reuses the answer: a drag asks every frame.
    /// </summary>
    internal ReadOnlySpan<double> SolidsNear(double x, double z, double halfX, double halfZ, TSet? carriedSet = null, int carried = -1)
    {
        _solids.Clear();
        foreach (var set in Scatters.All)
        {
            if (set.Shape is not { } shape) continue;
            var skipped = ReferenceEquals(set, carriedSet) ? carried : -1;
            for (var i = 0; i < set.Count; i++)
            {
                var place = set.Translation(i);
                if (i == skipped || Math.Abs(place.X - x) > halfX + SolidMargin || Math.Abs(-place.Z - z) > halfZ + SolidMargin) continue;
                if (set.IsShown(i)) AddSolid(shape, place, set.Rotation(i), set.Scale(i), x, z, halfX, halfZ);
            }
        }
        foreach (var placed in Placed.All.Values)
            if (placed.Shown && placed.Shape is { } shape)
                AddSolid(shape, placed.Translation, placed.Rotation, placed.Scale, x, z, halfX, halfZ);
        return CollectionsMarshal.AsSpan(_solids);
    }

    private void AddSolid(ObstacleShape shape, Vector3 translation, Quaternion rotation, Vector3 scale,
        double x, double z, double halfX, double halfZ)
    {
        var (min, max) = shape.WorldBounds(translation, rotation, scale);
        if (min.X >= x + halfX || max.X <= x - halfX || -max.Z >= z + halfZ || -min.Z <= z - halfZ) return;
        _solids.Add(min.X);
        _solids.Add(max.X);
        _solids.Add(-max.Z);
        _solids.Add(-min.Z);
        _solids.Add(min.Y);
        _solids.Add(max.Y);
    }
}
