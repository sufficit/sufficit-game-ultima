using System.Numerics;
using Sufficit.Graphics;
using Sufficit.Graphics.Assets;
using Sufficit.Graphics.Geometry;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    // The server map's marks, as the Babylon.js game draws them: a coloured disc on each finished cell, and an amber
    // ring with the owner and the progress over each running job. Neither blocks the player nor takes a click.
    private readonly Dictionary<(long X, long Z), Node> _mapTiles = [];
    private readonly Dictionary<string, GraphicsMapJob> _mapJobs = new(StringComparer.Ordinal);
    private readonly WorldMapMarks _mapMarks = new();
    private readonly Dictionary<string, Material> _mapTileMaterials = new(StringComparer.Ordinal);
    private Material? _mapJobGlow;

    /// <summary>Map cells and running jobs drawn, for the measurement probe.</summary>
    internal (int Tiles, int Jobs) MapMarkCount => (_mapTiles.Count, _mapJobs.Count);

    // The whole list each time; cells that left it lose their disc.
    private void SetMapTiles(string json)
    {
        var (changed, gone) = _mapMarks.UpdateTiles(json);
        foreach (var (cx, cz, type) in changed)
        {
            if (WorldMapTile.Color(type) is not { } color) continue;
            var key = (cx, cz);
            if (_mapTiles.TryGetValue(key, out var current)) Scene.Nodes.Remove(current);
            if (!_mapTileMaterials.TryGetValue(type, out var material))
            {
                material = _mapTileMaterials[type] = new Material
                {
                    Name = "map-" + type, BaseColorFactor = color, MetallicFactor = 0, RoughnessFactor = 1,
                    AlphaMode = color.W < 1 ? AlphaMode.Blend : AlphaMode.Opaque,
                };
            }
            var disc = GraphicsShapes.SmoothCylinder(WorldMapTile.Thickness, WorldMapTile.Radius, WorldMapTile.Radius, 24, material);
            _mapTiles[key] = Scene.Add(new Node("map-tile") { Mesh = MeshBuilder.ToMesh("map-tile", disc), Translation = MapPoint(cx, cz, WorldMapTile.Lift) });
        }
        foreach (var key in gone)
        {
            Scene.Nodes.Remove(_mapTiles[key]);
            _mapTiles.Remove(key);
        }
    }

    // The whole list each time; the engine says which labels to draw again (WorldMapMarks).
    private void SetMapJobs(string json)
    {
        var (changed, gone) = _mapMarks.UpdateJobs(json);
        foreach (var (id, cx, cz, text, rewritten) in changed)
        {
            if (_mapJobs.TryGetValue(id, out var job))
            {
                if (rewritten)
                {
                    Scene.Nodes.Remove(job.Label);
                    job = job with { Label = Scene.Add(Label(text, tall: WorldMapJob.LineTall, stateTone: WorldMapJob.LineTone)) };
                }
                _mapJobs[id] = job = job with { X = cx, Z = cz };
            }
            else
            {
                _mapJobGlow ??= new Material { Name = "map-job", BaseColorFactor = new(0, 0, 0, 1), EmissiveFactor = WorldMapJob.RingGlow, MetallicFactor = 0, RoughnessFactor = 1 };
                var ring = Scene.Add(new Node("map-job") { Mesh = MeshBuilder.ToMesh("map-job", GraphicsShapes.Torus(WorldMapJob.RingDiameter, WorldMapJob.RingThickness, 24, _mapJobGlow)) });
                _mapJobs[id] = job = new(cx, cz, ring, Scene.Add(Label(text, tall: WorldMapJob.LineTall, stateTone: WorldMapJob.LineTone)));
            }
            PlaceMapJob(job);
        }
        foreach (var id in gone)
        {
            Scene.Nodes.Remove(_mapJobs[id].Ring);
            Scene.Nodes.Remove(_mapJobs[id].Label);
            _mapJobs.Remove(id);
        }
    }

    // After the ground changed: every mark goes back to its height above it.
    private void SettleMapMarks()
    {
        foreach (var (key, tile) in _mapTiles) tile.Translation = MapPoint(key.X, key.Z, WorldMapTile.Lift);
        foreach (var job in _mapJobs.Values) PlaceMapJob(job);
    }

    // Each frame: the job labels turn to the camera.
    private void TurnMapLabels()
    {
        if (_renderer is null || _mapJobs.Count == 0) return;
        var eye = _renderer.Camera.Position;
        foreach (var job in _mapJobs.Values)
        {
            var position = job.Label.Translation;
            job.Label.Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitY, WorldLabelTurn.Yaw(eye.X, eye.Z, position.X, position.Z));
        }
    }

    private void PlaceMapJob(GraphicsMapJob job)
    {
        job.Ring.Translation = MapPoint(job.X, job.Z, WorldMapJob.RingLift);
        job.Label.Translation = MapPoint(job.X, job.Z, WorldMapJob.LineLift);
    }

    private Vector3 MapPoint(long cx, long cz, double lift)
    {
        var (x, y, z) = WorldMapMarks.Place(cx, cz, lift, GroundHeight);
        return ToGraphics(x, y, z);
    }
}
