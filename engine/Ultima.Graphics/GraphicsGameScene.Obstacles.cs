using Sufficit.Graphics;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    // The garden objects that block the player, as the Babylon.js game registers them: the engine decides what blocks
    // (WorldObstacleRules) and builds the circles, steps and camera blockers (PlayerObstacles). The scene only lists
    // the copies it shows, whenever that set changes. The list is empty inside a building, which has its own camera boxes.
    private readonly PlayerObstacles _obstacles = new();
    private bool _obstaclesDirty = true;

    /// <summary>Objects blocking the player, for the measurement probe.</summary>
    internal int ObstacleCount => _obstacles.Count;

    private void SyncObstacles()
    {
        if (!_obstaclesDirty) return;
        _obstaclesDirty = false;
        SyncRootSoil();
        _obstacles.Clear();
        foreach (var set in _scatters)
            _obstacles.Add(set, _held is { Attached: true } held && held.Item.Set == set ? held.Item.Index : -1);
        _placed.AddTo(_obstacles);
        _carveRoofs.AddTo(_obstacles);
        _playerSession.Movement.SetColliders(_obstacles.Colliders);
        _playerSession.StepSurfaces.Set(_obstacles.Steps);
    }
}
