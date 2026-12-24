using Sufficit.Graphics;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    // The garden objects that block the player, as the Babylon.js game registers them: the engine decides what blocks
    // (WorldObstacleRules) and receives the circles and the low steppable triangles whenever the drawn set changes.
    private readonly Dictionary<Node, GraphicsObstacleShape> _placementShapes = [];
    private bool _obstaclesDirty = true;

    /// <summary>Objects blocking the player, for the measurement probe.</summary>
    internal int ObstacleCount { get; private set; }

    private void SyncObstacles()
    {
        if (!_obstaclesDirty) return;
        _obstaclesDirty = false;
        SyncRootSoil();
        var colliders = new List<double>();
        var steps = new List<double>();
        var count = 0;
        foreach (var set in _scatters)
        {
            if (set.Shape is not { } shape) continue;
            var copies = set.Current;
            for (var i = 0; i < copies.Count; i++)
                if (copies.IsVisible(i) && !Holds(set, i) && shape.Append(colliders, steps, copies.Translation(i), copies.Rotation(i), copies.Scale(i),
                    set.Radius, WorldObstacleRules.TrunkScale(set.Asset), count)) count++;
        }
        foreach (var (uid, node) in _placements)
        {
            if (!node.Visible || !_placementAssets.TryGetValue(uid, out var asset) || WorldObstacleRules.Label(asset, true) is null) continue;
            if (!_placementShapes.TryGetValue(node, out var shape)) _placementShapes[node] = shape = GraphicsObstacleShape.From(node);
            if (shape.Append(colliders, steps, node.Translation, node.Rotation, node.Scale, 0, WorldObstacleRules.TrunkScale(asset), count)) count++;
        }
        BrowserExports.SetColliders([.. colliders]);
        BrowserExports.SetStepSurfaces([.. steps]);
        ObstacleCount = count;
    }
}
