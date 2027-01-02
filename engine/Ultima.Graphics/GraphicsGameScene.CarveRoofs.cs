using Sufficit.Graphics;
using Sufficit.Graphics.Assets;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    // Draws the engine's rock slabs over closed excavations, as the Babylon.js game does. A click passes through them.
    // The engine keeps them and says which to draw, hide and remove (WorldCarveRoofLayer).
    private WorldCarveRoofLayer<Node>? _carveRoofLayer;
    private WorldCarveRoofLayer<Node> CarveRoofs => _carveRoofLayer ??= new(_garden.Roofs, DrawCarveRoof,
        (node, shown) => node.Visible = shown, node => Scene.Nodes.Remove(node));
    private Material? _carveRock;

    /// <summary>Rock roofs drawn over closed excavations, for the measurement probe.</summary>
    internal int CarveRoofCount => CarveRoofs.Shown;

    private void SyncCarveRoofs() => CarveRoofs.Sync(_world.Ground.Edits.Carves, _world.Ground.Surface);

    private void HideCollectedRoofs() => CarveRoofs.Refresh(_garden.Scatters.Collected);

    private Node DrawCarveRoof(WorldCarveRoof roof)
    {
        _carveRock ??= CarveRock();
        var mesh = new Mesh { Name = "carve-ceil" };
        mesh.Primitives.Add(GraphicsShapes.SmoothCylinder(WorldCarveRoofs.Thickness, roof.Radius, roof.Radius, WorldCarveRoofs.Sides, _carveRock));
        return Scene.Add(new Node("carve-ceil") { Mesh = mesh, Translation = roof.Translation });
    }

    private static Material CarveRock()
    {
        var material = GraphicsModelBuilder.Material(new() { Id = "carve-rock", Texture = "rock" });
        // The texture's own colours, without scene light, as in the Babylon.js game.
        material.Unlit = true;
        return material;
    }
}
