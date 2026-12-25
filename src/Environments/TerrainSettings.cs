using System.Net.Http.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

using Ultima.Models.Core;
using Ultima.Terrain;

namespace Ultima.Environments;

public sealed record TerrainSettings(double HalfSize, SpawnPoint Spawn, MapPoint Guide, MapPoint Wanderer)
{
    internal bool IsValid() => HalfSize is >= 32 and <= 400 && Spawn is not null && Guide is not null && Wanderer is not null &&
        new[] { Spawn.X, Spawn.Z, Guide.X, Guide.Z, Wanderer.X, Wanderer.Z }.All(coordinate => Math.Abs(coordinate) <= HalfSize) &&
        Math.Abs(Spawn.Ry) <= Math.Tau;

    // The same characters, standing where this environment puts them.
    internal WorldCast Place(WorldCast cast) => cast with
    {
        GuideX = Guide.X, GuideZ = Guide.Z, CompanionHomeX = Wanderer.X, CompanionHomeZ = Wanderer.Z,
    };
}
