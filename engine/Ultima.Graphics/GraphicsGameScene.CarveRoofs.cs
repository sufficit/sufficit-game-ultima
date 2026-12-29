using Sufficit.Graphics;
using Sufficit.Graphics.Assets;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    // Draws the engine's rock slabs over closed excavations, as the Babylon.js game does. A click passes through them.
    private readonly WorldCarveRoofs _carveRoofs = new();
    private readonly List<Node> _carveRoofNodes = [];
    private Material? _carveRock;

    /// <summary>Rock roofs drawn over closed excavations, for the measurement probe.</summary>
    internal int CarveRoofCount => _carveRoofNodes.Count(node => node.Visible);

    private void SyncCarveRoofs()
    {
        foreach (var node in _carveRoofNodes) Scene.Nodes.Remove(node);
        _carveRoofNodes.Clear();
        _carveRoofs.Sync(_world.Ground.Edits.Carves, _world.Ground.Surface);
        foreach (var roof in _carveRoofs.All)
        {
            _carveRock ??= CarveRock();
            var mesh = new Mesh { Name = "carve-ceil" };
            mesh.Primitives.Add(GraphicsShapes.SmoothCylinder(WorldCarveRoofs.Thickness, roof.Radius, roof.Radius, WorldCarveRoofs.Sides, _carveRock));
            _carveRoofNodes.Add(Scene.Add(new Node("carve-ceil") { Mesh = mesh, Translation = roof.Translation }));
        }
    }

    private void HideCollectedRoofs()
    {
        _carveRoofs.Refresh(_scatters.Collected);
        for (var i = 0; i < _carveRoofNodes.Count; i++) _carveRoofNodes[i].Visible = _carveRoofs.All[i].Shown;
    }

    private static Material CarveRock()
    {
        var material = GraphicsModelBuilder.Material(new() { Id = "carve-rock", Texture = "rock" });
        // The texture's own colours, without scene light, as in the Babylon.js game.
        material.Unlit = true;
        return material;
    }
}
