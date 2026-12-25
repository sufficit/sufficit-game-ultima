using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

using Ultima.Models.Core;
using Ultima.Terrain;

namespace Ultima.Environments;

public sealed record EnvironmentDefinition(string Id, string Name, string Description,
    TerrainSettings? Terrain, SceneSettings? Scene, WorldMechanics? Mechanics = null)
{
    // What the scene receives: empty when the environment states no mechanics and takes those of its kind.
    internal string MechanicsJson() =>
        Mechanics is null ? "" : JsonSerializer.Serialize(Mechanics, EnvironmentJson.Default.WorldMechanics);

    // What the scene receives: empty for an authored scene, which has no terrain.
    internal string TerrainJson() =>
        Terrain is null ? "" : JsonSerializer.Serialize(Terrain, EnvironmentJson.Default.TerrainSettings);

    internal bool IsValid() =>
        ValidId(Id) && !string.IsNullOrWhiteSpace(Name) && Name.Length <= 80 &&
        (Terrain is not null ? Scene is null && Terrain.IsValid() : Scene?.IsValid() == true);

    internal static bool ValidId(string? value) => value is { Length: >= 1 and <= 64 } &&
        value.All(character => char.IsAsciiLetterLower(character) || char.IsAsciiDigit(character) || character is '-' or '_');
}
