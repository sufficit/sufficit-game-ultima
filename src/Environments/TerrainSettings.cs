using System.Net.Http.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

using Ultima.Models.Core;

namespace Ultima.Environments;

public sealed record TerrainSettings(double HalfSize, SpawnPoint Spawn, MapPoint Guide, MapPoint Wanderer)
{
    internal bool IsValid() => HalfSize is >= 32 and <= 400 && Spawn is not null && Guide is not null && Wanderer is not null &&
        new[] { Spawn.X, Spawn.Z, Guide.X, Guide.Z, Wanderer.X, Wanderer.Z }.All(coordinate => Math.Abs(coordinate) <= HalfSize) &&
        Math.Abs(Spawn.Ry) <= Math.Tau;
}
