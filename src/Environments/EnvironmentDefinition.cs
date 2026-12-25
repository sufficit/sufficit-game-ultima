using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

using Ultima.Models.Core;
using Ultima.Terrain;

namespace Ultima.Environments;

public sealed record EnvironmentDefinition(string Id, string Name, string Description,
    TerrainSettings? Terrain, SceneSettings? Scene, WorldMechanics? Mechanics = null,
    ContentSettings? Content = null)
{
    // What the scene receives: empty when the environment states no mechanics and takes those of its kind.
    internal string MechanicsJson() =>
        Mechanics is null ? "" : JsonSerializer.Serialize(Mechanics, EnvironmentJson.Default.WorldMechanics);

    // What the scene receives: empty for an authored scene, which has no terrain.
    internal string TerrainJson() =>
        Terrain is null ? "" : JsonSerializer.Serialize(Terrain, EnvironmentJson.Default.TerrainSettings);

    // What the scene receives: empty when the environment keeps the rules and items of its kind.
    internal string ContentJson() =>
        Content is null ? "" : JsonSerializer.Serialize(Content, EnvironmentJson.Default.ContentSettings);

    internal bool IsValid() =>
        ValidId(Id) && !string.IsNullOrWhiteSpace(Name) && Name.Length <= 80 && Content?.IsValid() != false && SpeaksForItsCharacters() &&
        (Terrain is not null ? Scene is null && Terrain.IsValid() : Scene?.IsValid() == true && PlacesItsCharacters(Scene));

    // A room has no default places: the garden's would fall outside it or in the furniture.
    private bool PlacesItsCharacters(SceneSettings scene) =>
        (Mechanics?.Guide != true || scene.Guide is not null) && (Mechanics?.Companion != true || scene.Wanderer is not null);

    // Only a room reads authored dialogue, and only for a character it has: anything else would be silently ignored.
    private bool SpeaksForItsCharacters() => Content?.Dialogue is not { } dialogue || (Scene is not null &&
        (dialogue.Guide is null || Mechanics?.Guide == true) && (dialogue.Companion is null || Mechanics?.Companion == true));

    internal static bool ValidId(string? value) => value is { Length: >= 1 and <= 64 } &&
        value.All(character => char.IsAsciiLetterLower(character) || char.IsAsciiDigit(character) || character is '-' or '_');
}
