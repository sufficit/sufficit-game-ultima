namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    // The garden objects that block the player: the engine decides what blocks and when to build it again
    // (WorldGardenObjects). Nothing blocks inside a building this way, which has its own camera boxes.

    /// <summary>Objects blocking the player, for the measurement probe.</summary>
    internal int ObstacleCount => _garden.Obstacles.Count;

    private void SyncObstacles()
    {
        if (!_garden.IsStale(_playerSession)) return;
        SyncRootSoil();
        var carried = _held is { Attached: true } held ? held.Item : null;
        _garden.Block(_playerSession, carried?.Set, carried?.Index ?? -1);
    }
}
