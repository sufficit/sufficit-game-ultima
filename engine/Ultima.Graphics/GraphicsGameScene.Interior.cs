using System.Numerics;
using Sufficit.Graphics;
using Sufficit.Graphics.Assets;
using Sufficit.Graphics.Geometry;
using Sufficit.Graphics.WebGpu;
using Ultima.Environments;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    private WorldRoom _room = new([], []);
    private readonly List<(WorldRoomSurfaces.Surface Surface, Material Material)> _stationMaterials = [];

    internal async Task BuildInteriorAsync(SceneSettings interior)
    {
        // The engine builds the room from its boxes; this only draws the surfaces.
        var walk = interior.Walk;
        var room = new WorldRoom(Array.ConvertAll(interior.Stations, station => station.Id),
            walk is null ? [] : [walk.MinX, walk.MaxX, walk.MinZ, walk.MaxZ]);
        foreach (var box in interior.Boxes)
            room.Add(new(box.X, box.Y, box.Z, box.Width, box.Height, box.Depth), box.Color, box.Material, box.Station, box.Solid);
        foreach (var box in interior.Colliders ?? [])
            room.AddInvisible(new(box.X, box.Y, box.Z, box.Width, box.Height, box.Depth));
        _room = room;
        _playerSession.EnterRoom(_world.Cast, room, interior.Camera.Radius);

        var textures = await InteriorTexturesAsync(interior);
        foreach (var surface in room.Surfaces.All)
        {
            var look = surface.Look;
            var material = new Material
            {
                Name = surface.Name,
                BaseColorFactor = room.Surfaces.Colour(surface),
                MetallicFactor = 0,
                RoughnessFactor = look.Roughness,
                AlphaMode = look.SeeThrough ? AlphaMode.Blend : AlphaMode.Opaque,
                DoubleSided = look.SeeThrough,
                EmissiveFactor = surface.Glow
            };
            if (surface.Finish is not null && textures.TryGetValue(surface.Finish, out var texture)) material.BaseColorTexture = texture;
            if (surface.Station is not null) _stationMaterials.Add((surface, material));
            var boxes = surface.Boxes.ToArray();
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
                Light = new Light { Name = "interior-light", Kind = LightKind.Point, Color = WorldRoomLight.LampColour,
                    Range = WorldRoomLight.LampRange, Intensity = WorldRoomLight.Lamp(point.Intensity) }
            });
        foreach (var sign in interior.Signs ?? [])
        {
            var label = Label(WorldLabelText.Sign(sign.Text), (float)sign.Width, (float)sign.Height);
            label.Translation = ToGraphics(sign.X, sign.Y - sign.Height / 2, sign.Z);
            Scene.Add(label);
        }
    }

    private async Task<Dictionary<string, TextureReference>> InteriorTexturesAsync(SceneSettings interior)
    {
        var textures = new Dictionary<string, TextureReference>(StringComparer.Ordinal);
        if (AssetBase is null) return textures;
        _http ??= new HttpClient { BaseAddress = new Uri(AssetBase) };
        foreach (var finish in interior.Boxes.Select(box => box.Material).OfType<string>().Distinct())
        {
            if (!WorldRoomFinish.Of(finish).Pictured) continue;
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
        _playerSession.PlaceBody(_sim, walk?.X ?? 0, walk?.Z ?? 0, walk?.Yaw ?? 0);
        _camera.EnterRoom(interior.Camera.Alpha, interior.Camera.Beta, interior.Camera.Radius, walk is null ? null : _sim.Yaw);
    }

    private void SelectInteriorStation(string station)
    {
        if (!_room.Surfaces.Choose(station)) return;
        foreach (var (surface, material) in _stationMaterials) material.BaseColorFactor = _room.Surfaces.Colour(surface);
    }

    private void ApplyInteriorLighting(SceneLighting lighting, string background)
    {
        lighting.Background = WorldColour.Read(background);
        var (x, y, z) = WorldRoomLight.SunTravel;
        lighting.SunDirection = ToGraphics(x, y, z);
        lighting.SunColor = WorldRoomLight.SunColour;
        lighting.SunIntensity = WorldRoomLight.SunIntensity;
        lighting.HemisphereIntensity = WorldRoomLight.Ambient(_ambientPercent);
        lighting.EnvironmentIntensity = 0;
        lighting.Shadows = _projectedShadows;
        lighting.AmbientOcclusion = _occlusionPercent / 100f;
    }
}
