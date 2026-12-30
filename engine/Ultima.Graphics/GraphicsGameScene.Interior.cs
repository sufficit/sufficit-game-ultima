using System.Globalization;
using System.Numerics;
using Sufficit.Graphics;
using Sufficit.Graphics.Assets;
using Sufficit.Graphics.Geometry;
using Sufficit.Graphics.WebGpu;
using Ultima.Environments;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    private WorldRoomSolids _interiorSolids = new();
    private WorldRoomShelter _interiorShelter = new();
    private readonly List<(string Station, Material Material, Vector4 Color)> _stationMaterials = [];
    private string _interiorStation = "";

    internal async Task BuildInteriorAsync(SceneSettings interior)
    {
        var solids = new WorldRoomSolids();
        foreach (var box in interior.Boxes)
            if (box.Solid) solids.AddVisible(box.X, box.Y, box.Z, box.Width, box.Height, box.Depth);
        foreach (var box in interior.Colliders ?? [])
            solids.AddInvisible(box.X, box.Y, box.Z, box.Width, box.Height, box.Depth);
        _interiorSolids = solids;
        var shelter = new WorldRoomShelter();
        foreach (var box in interior.Boxes) shelter.Add(box.X, box.Y, box.Z, box.Width, box.Height, box.Depth);
        _interiorShelter = shelter;
        var walk = interior.Walk;
        double[] bounds = walk is null ? [] : [walk.MinX, walk.MaxX, walk.MinZ, walk.MaxZ];
        _playerSession.ConfigureAuthoredScene(_world.Cast, bounds, solids.Bounds, interior.Camera.Radius, solids.Visible);

        var textures = await InteriorTexturesAsync(interior);
        foreach (var group in interior.Boxes.GroupBy(box => (box.Color, box.Material, Station: walk is null ? box.Station : null)))
        {
            var (color, finish, station) = group.Key;
            var rgb = InteriorColor(color);
            var material = new Material
            {
                Name = $"interior:{color}:{finish}",
                BaseColorFactor = new Vector4(rgb, finish == "glass" ? .25f : 1),
                MetallicFactor = 0,
                RoughnessFactor = finish == "glass" ? .12f : .76f,
                AlphaMode = finish == "glass" ? AlphaMode.Blend : AlphaMode.Opaque,
                DoubleSided = finish == "glass",
                EmissiveFactor = rgb * (finish == "light" ? .8f : finish == "screen" ? .45f : 0)
            };
            if (finish is not null && textures.TryGetValue(finish, out var texture)) material.BaseColorTexture = texture;
            if (station is not null) _stationMaterials.Add((station, material, material.BaseColorFactor));
            var boxes = group.ToArray();
            Scene.Add(new Node(material.Name)
            {
                Mesh = MeshBuilder.ToMesh(material.Name, MeshBuilder.Box(Vector3.One, material)),
                Instances = new NodeInstances(
                    Array.ConvertAll(boxes, box => ToGraphics(box.X, box.Y, box.Z)),
                    Array.ConvertAll(boxes, _ => Quaternion.Identity),
                    Array.ConvertAll(boxes, box => new Vector3((float)box.Width, (float)box.Height, (float)box.Depth)))
            });
        }
        foreach (var point in interior.Lights ?? [])
            Scene.Add(new Node("interior-light")
            {
                Translation = ToGraphics(point.X, point.Y, point.Z),
                Light = new Light { Name = "interior-light", Kind = LightKind.Point, Color = new(1, .94f, .84f),
                    Range = 8, Intensity = (float)point.Intensity * 16 }
            });
        foreach (var sign in interior.Signs ?? [])
        {
            var label = Label(GraphicsLabelFont.Plain(sign.Text, 64), (float)sign.Width, (float)sign.Height);
            label.Translation = ToGraphics(sign.X, sign.Y - sign.Height / 2, sign.Z);
            Scene.Add(label);
        }
        SelectInteriorStation(interior.Stations.FirstOrDefault()?.Id ?? "");
    }

    private async Task<Dictionary<string, TextureReference>> InteriorTexturesAsync(SceneSettings interior)
    {
        var textures = new Dictionary<string, TextureReference>(StringComparer.Ordinal);
        if (AssetBase is null) return textures;
        _http ??= new HttpClient { BaseAddress = new Uri(AssetBase) };
        foreach (var finish in interior.Boxes.Select(box => box.Material).OfType<string>().Distinct())
        {
            if (finish is not ("wood" or "carpet" or "stone")) continue;
            try
            {
                var bytes = await _http.GetByteArrayAsync($"materials/interiors/{finish}.webp");
                textures[finish] = new TextureReference { Texture = new Texture {
                    Name = finish, Image = new Image { Name = finish, MimeType = "image/webp", Data = bytes }
                } };
            }
            catch (HttpRequestException) { /* Preserve the authored color when a finish cannot be fetched. */ }
        }
        return textures;
    }

    private void ResetInteriorPose(SceneSettings interior)
    {
        var walk = interior.Walk;
        _sim.Place(walk?.X ?? 0, walk?.Z ?? 0, walk?.Yaw ?? 0);
        ResetPlayerJump();
        (_camera.Alpha, _camera.Beta, _camera.Radius) = (walk is null ? interior.Camera.Alpha : -Math.PI / 2 - _sim.Yaw,
            interior.Camera.Beta, interior.Camera.Radius);
        _camera.View = PlayerCameraView.Rear;
        _playerSession.Movement.Stop();
        _playerSession.Camera.Reset(_sim.Yaw);
    }

    private void SelectInteriorStation(string station)
    {
        if (_interior?.Stations.Any(candidate => candidate.Id == station) != true) return;
        _interiorStation = station;
        foreach (var (id, material, color) in _stationMaterials)
            material.BaseColorFactor = id == station ? new Vector4(InteriorColor("#397B78"), color.W) : color;
    }

    private void ApplyInteriorLighting(SceneLighting lighting, string background)
    {
        lighting.Background = InteriorColor(background);
        lighting.SunDirection = ToGraphics(.4, -1, -.6);
        lighting.SunColor = new(.8f, .88f, 1);
        lighting.SunIntensity = .27f;
        lighting.HemisphereIntensity = .72f * _ambientPercent / 100;
        lighting.EnvironmentIntensity = 0;
        lighting.Shadows = _projectedShadows;
        lighting.AmbientOcclusion = _occlusionPercent / 100f;
    }

    private static Vector3 InteriorColor(string hex)
    {
        var value = int.Parse(hex.AsSpan(1), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
        return new Vector3((value >> 16) & 255, (value >> 8) & 255, value & 255) / 255;
    }
}
