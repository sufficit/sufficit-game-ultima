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

    private void Uproot(WorldCarryItem<GraphicsScatterSet> item, Vector3 place)
    {
        if (item.Root is not { } root) return;
        _rootHollows.Uproot(item.Id, place.X, place.Y, -place.Z, item.Bottom, root.Radius, WorldNowMs);
        DrawHollow(item.Id);
    }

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
        foreach (var id in _garden.Scatters.Relocations.Keys)
        {
            foreach (var set in _garden.Scatters.All)
            {
                var index = set.IndexOf(id);
                if (index < 0) continue;
                if (CarryItemOf(set, index) is { } item) FollowRootBall(item);
                break;
            }
        }
    }

    private void FollowRootBall(WorldCarryItem<GraphicsScatterSet> item)
    {
        if (item.Root is not { } root || !item.Set.IsMoved(item.Index)) return;
        if (!_rootBalls.TryGetValue(item.Id, out var ball))
        {
            _rootBalls[item.Id] = ball = Clod("garden-root-ball");
            ball.Scale = new((float)root.Radius, (float)root.Depth, (float)root.Radius);
        }
        ball.Translation = item.Set.Current.Translation(item.Index) + new Vector3(0, (float)WorldRootHollows.ClodHeight(item.Bottom, root.Depth), 0);
        ball.Visible = item.Set.IsShown(item.Index);
    }
}
