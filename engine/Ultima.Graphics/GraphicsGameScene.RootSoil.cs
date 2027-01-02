using System.Numerics;
using Sufficit.Graphics;
using Sufficit.Graphics.Assets;
using Sufficit.Graphics.Geometry;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    // Draws the earth of an uprooted plant: the clod that travels with it and the bare soil it left, which the engine
    // keeps and closes over weeks of world time (WorldRootHollows).
    private static readonly Material RootSoil = new()
    {
        Name = "garden-root-soil", BaseColorFactor = new(WorldRootHollows.Colour, 1), MetallicFactor = 0,
        RoughnessFactor = WorldRootHollows.Roughness,
    };

    private readonly WorldRootHollows _rootHollows = new();
    private readonly Dictionary<string, Node> _hollowNodes = new(StringComparer.Ordinal);
    private readonly Dictionary<string, Node> _rootBalls = new(StringComparer.Ordinal);
    private Mesh? _clod;

    private double WorldNowMs => double.IsFinite(_epochAnchor) ? WorldEpochMs + _now - _epochAnchor : WorldEpochMs;

    private Node Clod(string name) =>
        Scene.Add(new Node(name) { Mesh = _clod ??= MeshBuilder.ToMesh("garden-root-soil", MeshBuilder.Sphere(1, 14, 8, RootSoil)) });

    private void DrawHollow(string id)
    {
        if (_hollowNodes.Remove(id, out var old)) Scene.Nodes.Remove(old);
        var hollow = _rootHollows.All[id];
        var node = _hollowNodes[id] = Clod("garden-root-hollow");
        node.Translation = ToGraphics(hollow.X, hollow.Y, hollow.Z);
        Regrow(node, hollow);
    }

    private void Regrow(Node node, WorldRootHollow hollow)
    {
        var bare = (float)WorldRootHollows.Bare(hollow, WorldNowMs);
        node.Visible = bare > 0;
        if (bare > 0) node.Scale = new(bare, WorldRootHollows.HalfThickness, bare);
    }

    // The engine replanted the plant: neither its bare soil nor its clod is drawn.
    private void ClearRootSoil(string id)
    {
        if (_hollowNodes.Remove(id, out var hollow)) Scene.Nodes.Remove(hollow);
        if (_rootBalls.Remove(id, out var ball)) Scene.Nodes.Remove(ball);
    }

    // Moved plants show their clod as soon as their model is here; runs when the drawn set changes.
    private void SyncRootSoil()
    {
        foreach (var (id, node) in _hollowNodes) Regrow(node, _rootHollows.All[id]);
        foreach (var (set, index) in _garden.Scatters.Moved())
            if (WorldCarryChoice.Item(set, index) is { } item) FollowRootBall(item);
    }

    // The engine says whether the plant carries a clod, where and how large (WorldCarryItem.Clod).
    private void FollowRootBall(WorldCarryItem<GraphicsScatterSet> item)
    {
        if (item.Clod is not { } clod) return;
        if (!_rootBalls.TryGetValue(item.Id, out var ball))
        {
            _rootBalls[item.Id] = ball = Clod("garden-root-ball");
            ball.Scale = clod.HalfSize;
        }
        ball.Translation = ToGraphics(clod.Centre.X, clod.Centre.Y, clod.Centre.Z);
        ball.Visible = clod.Shown;
    }
}
