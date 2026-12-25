using Sufficit.Graphics;
using Sufficit.Graphics.Assets;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    // The rock slab over an excavation that lies below all the ground around it, as the Babylon.js game draws it.
    // It stops the camera, a click passes through it, and it leaves the scene once collected.
    private const float CarveRoofThickness = .5f;
    private const int CarveRoofSides = 24;
    private readonly List<(string Id, Node Node, ObstacleShape Shape)> _carveRoofs = [];
    private Material? _carveRock;

    /// <summary>Rock roofs drawn over closed excavations, for the measurement probe.</summary>
    internal int CarveRoofCount => _carveRoofs.Count(roof => roof.Node.Visible);

    private void SyncCarveRoofs()
    {
        foreach (var roof in _carveRoofs) Scene.Nodes.Remove(roof.Node);
        _carveRoofs.Clear();
        foreach (var op in _world.Ground.Edits.Carves)
        {
            if (!double.IsFinite(op.X + op.Z + op.R + op.Y1) || op.R <= 0 || !_world.Ground.Surface.CanCoverCarve(op.X, op.Z, op.R, op.Y1)) continue;
            _carveRock ??= CarveRock();
            var mesh = new Mesh { Name = "carve-ceil" };
            mesh.Primitives.Add(GraphicsShapes.SmoothCylinder(CarveRoofThickness, (float)op.R, (float)op.R, CarveRoofSides, _carveRock));
            var node = Scene.Add(new Node("carve-ceil")
            {
                Mesh = mesh, Translation = ToGraphics(op.X, op.Y1 + CarveRoofThickness / 2, op.Z),
            });
            _carveRoofs.Add((op.ResourceId("roof"), node, GraphicsObstacleShape.From(mesh)));
        }
    }

    private void HideCollectedRoofs()
    {
        foreach (var roof in _carveRoofs) roof.Node.Visible = !_collected.Contains(roof.Id);
    }

    private void AddCarveRoofBlockers()
    {
        foreach (var (_, node, shape) in _carveRoofs)
            if (node.Visible) _obstacles.AddCameraBlocker(shape, node.Translation, node.Rotation, node.Scale);
    }

    private static Material CarveRock()
    {
        var material = GraphicsModelBuilder.Material(new() { Id = "carve-rock", Texture = "rock" });
        // The texture's own colours, without scene light, as in the Babylon.js game.
        material.Unlit = true;
        return material;
    }
}
