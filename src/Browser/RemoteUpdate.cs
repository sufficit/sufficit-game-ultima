using System.Text.Json.Serialization;

namespace Ultima.Browser;

/// <summary>A remote player update for the Graphics scene: op is add, remove or pose.</summary>
internal sealed record RemoteUpdate(
    [property: JsonPropertyName("op")] string Op, [property: JsonPropertyName("id")] string Id,
    [property: JsonPropertyName("name")] string? Name, [property: JsonPropertyName("x")] double X,
    [property: JsonPropertyName("z")] double Z, [property: JsonPropertyName("yaw")] double Yaw);
