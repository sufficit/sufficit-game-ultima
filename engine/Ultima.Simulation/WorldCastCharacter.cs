using System.Text.Json;

namespace Ultima.Terrain;

/// <summary>A character of a scene's snapshot. Data holds its looks and task, and lives as long as the parsed document.</summary>
internal readonly record struct WorldCastCharacter(string Id, string Name, WorldCastEntry Place, JsonElement Data);
