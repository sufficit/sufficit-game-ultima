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
}
