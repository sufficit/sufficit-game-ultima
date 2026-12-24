using System.Globalization;
using System.Numerics;
using System.Text.Json;
using Sufficit.Graphics;
using Sufficit.Graphics.Assets;
using Sufficit.Graphics.Geometry;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    // The server map's marks, as the Babylon.js game draws them: a coloured disc on each finished cell, and an amber
    // ring with the owner and the progress over each running job. Neither blocks the player nor takes a click.
    private const float MapTileRadius = 1.9f, MapTileThickness = .01f, MapJobLabelTall = .4f;
    private const double MapTileLift = .05, MapJobLift = .3, MapJobLabelLift = 1.5;
    private const int MapOwnerLimit = 16;
    private readonly Dictionary<(long X, long Z), (string Type, Node Node)> _mapTiles = [];
    private readonly Dictionary<string, MapJob> _mapJobs = new(StringComparer.Ordinal);
    private readonly Dictionary<string, Material> _mapTileMaterials = new(StringComparer.Ordinal);
    private Material? _mapJobGlow;

    private sealed record MapJob(long X, long Z, Node Ring, Node Label, string Text);

    /// <summary>Map cells and running jobs drawn, for the measurement probe.</summary>
    internal (int Tiles, int Jobs) MapMarkCount => (_mapTiles.Count, _mapJobs.Count);

    // {"cx,cz": {type}}: the whole list each time; cells that left it lose their disc.
    private void SetMapTiles(string json)
    {
        using var document = JsonDocument.Parse(json);
        var remaining = new HashSet<(long, long)>(_mapTiles.Keys);
        if (document.RootElement.ValueKind == JsonValueKind.Object)
        {
            foreach (var tile in document.RootElement.EnumerateObject())
            {
                var cell = tile.Name.Split(',');
                if (cell.Length != 2 || !long.TryParse(cell[0], NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var cx) ||
                    !long.TryParse(cell[1], NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var cz)) continue;
                if (MapText(tile.Value, "type") is not { } type || MapTileColor(type) is not { } color) continue;
                var key = (cx, cz);
                remaining.Remove(key);
                if (_mapTiles.TryGetValue(key, out var current))
                {
                    if (current.Type == type) continue;
                    Scene.Nodes.Remove(current.Node);
                }
                if (!_mapTileMaterials.TryGetValue(type, out var material))
                {
                    material = _mapTileMaterials[type] = new Material
                    {
                        Name = "map-" + type, BaseColorFactor = color, MetallicFactor = 0, RoughnessFactor = 1,
                        AlphaMode = color.W < 1 ? AlphaMode.Blend : AlphaMode.Opaque,
                    };
                }
                var disc = GraphicsShapes.SmoothCylinder(MapTileThickness, MapTileRadius, MapTileRadius, 24, material);
                _mapTiles[key] = (type, Scene.Add(new Node("map-tile") { Mesh = MeshBuilder.ToMesh("map-tile", disc), Translation = MapPoint(cx, cz, MapTileLift) }));
            }
        }
        foreach (var key in remaining)
        {
            Scene.Nodes.Remove(_mapTiles[key].Node);
            _mapTiles.Remove(key);
        }
    }

    // [{id, cx, cz, ownerName, progress}]: the whole list each time; a label is redrawn only when its text changes.
    private void SetMapJobs(string json)
    {
        using var document = JsonDocument.Parse(json);
        var remaining = new HashSet<string>(_mapJobs.Keys, StringComparer.Ordinal);
        if (document.RootElement.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in document.RootElement.EnumerateArray())
            {
                if (item.ValueKind != JsonValueKind.Object) continue;
                double x = Number(item, "cx"), z = Number(item, "cz"), progress = Number(item, "progress");
                if (MapText(item, "id") is not { Length: > 0 } id || !double.IsFinite(x + z)) continue;
                var owner = GraphicsLabelFont.Plain(MapText(item, "ownerName") ?? "?", MapOwnerLimit).Trim();
                var percent = Math.Round(Math.Clamp(double.IsFinite(progress) ? progress : 0, 0, 1) * 100);
                var text = FormattableString.Invariant($"{owner} - {percent}%");
                long cx = (long)x, cz = (long)z;
                remaining.Remove(id);
                if (_mapJobs.TryGetValue(id, out var job))
                {
                    if (job.Text == text && job.X == cx && job.Z == cz) continue;
                    if (job.Text != text)
                    {
                        Scene.Nodes.Remove(job.Label);
                        job = job with { Label = Scene.Add(Label(text, tall: MapJobLabelTall, stateTone: 0xFFD27D)), Text = text };
                    }
                    _mapJobs[id] = job = job with { X = cx, Z = cz };
                }
                else
                {
                    _mapJobGlow ??= new Material { Name = "map-job", BaseColorFactor = new(0, 0, 0, 1), EmissiveFactor = new(.95f, .62f, .12f), MetallicFactor = 0, RoughnessFactor = 1 };
                    var ring = Scene.Add(new Node("map-job") { Mesh = MeshBuilder.ToMesh("map-job", GraphicsShapes.Torus(3.2f, .2f, 24, _mapJobGlow)) });
                    _mapJobs[id] = job = new(cx, cz, ring, Scene.Add(Label(text, tall: MapJobLabelTall, stateTone: 0xFFD27D)), text);
                }
                PlaceMapJob(job);
            }
        }
        foreach (var id in remaining)
        {
            Scene.Nodes.Remove(_mapJobs[id].Ring);
            Scene.Nodes.Remove(_mapJobs[id].Label);
            _mapJobs.Remove(id);
        }
    }

    // After the ground changed: every mark goes back to its height above it.
    private void SettleMapMarks()
    {
        foreach (var (key, tile) in _mapTiles) tile.Node.Translation = MapPoint(key.X, key.Z, MapTileLift);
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
            job.Label.Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitY, MathF.Atan2(eye.X - position.X, eye.Z - position.Z));
        }
    }

    private static void PlaceMapJob(MapJob job)
    {
        job.Ring.Translation = MapPoint(job.X, job.Z, MapJobLift);
        job.Label.Translation = MapPoint(job.X, job.Z, MapJobLabelLift);
    }

    private static Vector3 MapPoint(long cx, long cz, double lift)
    {
        var center = BrowserExports.MapCellCenter(cx, cz);
        return ToGraphics(center[0], BrowserExports.Height(center[0], center[1]) + lift, center[1]);
    }

    private static Vector4? MapTileColor(string type) => type switch
    {
        "pit" => new(.22f, .15f, .10f, .92f),
        "path" => new(.78f, .68f, .48f, .90f),
        "water" => new(.16f, .42f, .72f, .80f),
        "rock" => new(.45f, .45f, .48f, 1),
        _ => null,
    };

    private static string? MapText(JsonElement element, string name) =>
        element.ValueKind == JsonValueKind.Object && element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;
}
