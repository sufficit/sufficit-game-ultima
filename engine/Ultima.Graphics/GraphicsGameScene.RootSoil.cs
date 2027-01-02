using System.Numerics;
using Sufficit.Graphics;
using Sufficit.Graphics.Assets;
using Sufficit.Graphics.Geometry;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    // Draws the earth of an uprooted plant: the clod that travels with it and the bare soil it left. The engine
    // says which to draw, resize, move and remove (WorldRootSoilLayer).
    private static readonly Material RootSoil = new()
    {
        Name = "garden-root-soil", BaseColorFactor = new(WorldRootHollows.Colour, 1), MetallicFactor = 0,
        RoughnessFactor = WorldRootHollows.Roughness,
    };

    private WorldRootSoilLayer<Node>? _rootSoilLayer;
    private WorldRootSoilLayer<Node> RootEarth => _rootSoilLayer ??= new(DrawHollow, DrawRootBall, RegrowHollow, PlaceRootBall, DropRootSoil);
    private Mesh? _clod;

    private double WorldNowMs => double.IsFinite(_epochAnchor) ? WorldEpochMs + _now - _epochAnchor : WorldEpochMs;

    private Node Clod(string name) =>
        Scene.Add(new Node(name) { Mesh = _clod ??= MeshBuilder.ToMesh("garden-root-soil", MeshBuilder.Sphere(1, 14, 8, RootSoil)) });

    private Node DrawHollow(WorldRootHollow hollow)
    {
        var node = Clod("garden-root-hollow");
        node.Translation = ToGraphics(hollow.X, hollow.Y, hollow.Z);
        return node;
    }

    private static void RegrowHollow(Node node, float bare)
    {
        node.Visible = bare > 0;
        if (bare > 0) node.Scale = new(bare, WorldRootHollows.HalfThickness, bare);
    }

    private Node DrawRootBall(Vector3 halfSize)
    {
        var node = Clod("garden-root-ball");
        node.Scale = halfSize;
        return node;
    }

    private static void PlaceRootBall(Node node, Vector3 centre, bool shown)
    {
        node.Translation = ToGraphics(centre.X, centre.Y, centre.Z);
        node.Visible = shown;
    }

    private void DropRootSoil(Node node) => Scene.Nodes.Remove(node);

    // Moved plants show their clod as soon as their model is here; runs when the drawn set changes.
    private void SyncRootSoil()
    {
        RootEarth.Regrow(WorldNowMs);
        foreach (var (set, index) in _garden.Scatters.Moved())
            if (WorldCarryChoice.Item(set, index) is { } item) RootEarth.Follow(item);
    }
}
