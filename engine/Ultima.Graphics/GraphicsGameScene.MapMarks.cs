using System.Numerics;
using Sufficit.Graphics;
using Sufficit.Graphics.Assets;
using Sufficit.Graphics.Geometry;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    // The server map's marks, as the Babylon.js game draws them: a coloured disc on each finished cell, and an amber
    // ring with the owner and the progress over each running job. Neither blocks the player nor takes a click.
    // The engine says which to draw, place and remove (WorldMapMarkLayer).
    private WorldMapMarkLayer<Node>? _mapMarkLayer;
    private WorldMapMarkLayer<Node> MapMarks => _mapMarkLayer ??= new(DrawMapTile, DrawMapRing, DrawMapLine, PlaceMapMark, DropMapMark);
    private readonly Dictionary<string, Material> _mapTileMaterials = new(StringComparer.Ordinal);
    private Material? _mapJobGlow;

    /// <summary>Map cells and running jobs drawn, for the measurement probe.</summary>
    internal (int Tiles, int Jobs) MapMarkCount => (MapMarks.Tiles.Count, MapMarks.Jobs.Count);

    private Node DrawMapTile(WorldMapTile tile)
    {
        if (!_mapTileMaterials.TryGetValue(tile.Type, out var material))
        {
            // The engine only shows cells whose type has a colour.
            var color = WorldMapTile.Color(tile.Type)!.Value;
            material = _mapTileMaterials[tile.Type] = new Material
            {
                Name = "map-" + tile.Type, BaseColorFactor = color, MetallicFactor = 0, RoughnessFactor = 1,
                AlphaMode = color.W < 1 ? AlphaMode.Blend : AlphaMode.Opaque,
            };
        }
        var disc = GraphicsShapes.SmoothCylinder(WorldMapTile.Thickness, WorldMapTile.Radius, WorldMapTile.Radius, 24, material);
        return Scene.Add(new Node("map-tile") { Mesh = MeshBuilder.ToMesh("map-tile", disc) });
    }

    private Node DrawMapRing()
    {
        _mapJobGlow ??= new Material { Name = "map-job", BaseColorFactor = new(0, 0, 0, 1), EmissiveFactor = WorldMapJob.RingGlow, MetallicFactor = 0, RoughnessFactor = 1 };
        return Scene.Add(new Node("map-job") { Mesh = MeshBuilder.ToMesh("map-job", GraphicsShapes.Torus(WorldMapJob.RingDiameter, WorldMapJob.RingThickness, 24, _mapJobGlow)) });
    }

    private Node DrawMapLine(string text) => Scene.Add(Label(text, tall: WorldMapJob.LineTall, stateTone: WorldMapJob.LineTone));

    private void PlaceMapMark(Node node, long cx, long cz, double lift)
    {
        var (x, y, z) = WorldMapMarks.Place(cx, cz, lift, GroundHeight);
        node.Translation = ToGraphics(x, y, z);
    }

    private void DropMapMark(Node node) => Scene.Nodes.Remove(node);

    // Each frame: the job labels turn to the camera.
    private void TurnMapLabels()
    {
        if (_renderer is null || MapMarks.Jobs.Count == 0) return;
        var eye = _renderer.Camera.Position;
        foreach (var job in MapMarks.Jobs.Values)
        {
            var position = job.Line.Translation;
            job.Line.Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitY, WorldLabelTurn.Yaw(eye.X, eye.Z, position.X, position.Z));
        }
    }
}
