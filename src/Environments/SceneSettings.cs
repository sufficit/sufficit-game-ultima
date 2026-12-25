using System.Net.Http.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

using Ultima.Models.Core;
using Ultima.Terrain;

namespace Ultima.Environments;

public sealed record SceneSettings(SceneCamera Camera, string Background, SceneStation[] Stations, SceneBox[] Boxes,
    SceneWalkSettings? Walk = null, SceneSign[]? Signs = null, SceneLight[]? Lights = null, SceneCollider[]? Colliders = null, SceneCastSettings? Cast = null,
    MapPoint? Guide = null, MapPoint? Wanderer = null)
{
    private static readonly Regex Hex = new("^#[0-9a-fA-F]{6}$", RegexOptions.CultureInvariant);

    internal bool IsValid() => Camera is { Radius: >= 1 and <= 100, Beta: > 0 and < 3.14 } &&
        new[] { Camera.Alpha, Camera.TargetX, Camera.TargetY, Camera.TargetZ }.All(value => Math.Abs(value) <= 500) &&
        IsColor(Background) && (Walk is null || Walk.IsValid()) && (Cast is null || Cast.IsValid()) &&
        Inside(Guide, 0) && Inside(Wanderer, PlayerCompanionMotion.PatrolRadius) &&
        (Signs is null || Signs.Length <= 24 && Signs.All(sign => sign is not null && sign.Text is { Length: > 0 and <= 64 } &&
            At(sign.X, sign.Y, sign.Z) && sign.Width is > 0 and <= 16 && sign.Height is > 0 and <= 8)) &&
        (Lights is null || Lights.Length <= 12 && Lights.All(light => light is not null &&
            At(light.X, light.Y, light.Z) && light.Intensity is > 0 and <= 4)) &&
        (Colliders is null || Colliders.Length <= 128 && Colliders.All(collider => collider is not null &&
            At(collider.X, collider.Y, collider.Z) && collider.Width is > 0 and <= 500 &&
            collider.Height is > 0 and <= 500 && collider.Depth is > 0 and <= 500)) &&
        Stations is { Length: <= 32 } && Boxes is { Length: >= 1 and <= 512 } &&
        Stations.All(station => station is not null && EnvironmentDefinition.ValidId(station.Id) &&
            !string.IsNullOrWhiteSpace(station.Name) && station.Name.Length <= 80) &&
        Stations.Select(station => station.Id).Distinct().Count() == Stations.Length &&
        Boxes.All(box => box is not null && box.Width is > 0 and <= 500 && box.Height is > 0 and <= 500 &&
            box.Depth is > 0 and <= 500 && Math.Abs(box.X) <= 500 && Math.Abs(box.Y) <= 500 && Math.Abs(box.Z) <= 500 &&
            IsColor(box.Color) && box.Material is (null or "wood" or "carpet" or "stone" or "glass" or "light" or "screen") && (box.Station is null || Stations.Any(station => station.Id == box.Station)));

    // The same characters, standing where this room puts them.
    internal WorldCast Place(WorldCast cast) => cast with
    {
        GuideX = Guide?.X ?? cast.GuideX, GuideZ = Guide?.Z ?? cast.GuideZ,
        CompanionHomeX = Wanderer?.X ?? cast.CompanionHomeX, CompanionHomeZ = Wanderer?.Z ?? cast.CompanionHomeZ,
    };

    // A character needs a walkable room, and room for its patrol inside the walking bounds.
    private bool Inside(MapPoint? point, double reach) => point is null || (Walk is not null &&
        point.X - reach > Walk.MinX + .26 && point.X + reach < Walk.MaxX - .26 &&
        point.Z - reach > Walk.MinZ + .26 && point.Z + reach < Walk.MaxZ - .26);

    private static bool At(double x, double y, double z) => Math.Abs(x) <= 500 && Math.Abs(y) <= 500 && Math.Abs(z) <= 500;

    private static bool IsColor(string? color) => color is { Length: 7 } && Hex.IsMatch(color);
}
