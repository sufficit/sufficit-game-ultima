using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Components.WebAssembly.Http;
using Microsoft.JSInterop;

namespace Ultima.Browser;

public sealed partial class LiveGame
{
    internal sealed record WorldMap(JsonElement? Tiles, JsonElement[]? Jobs, JsonElement[]? Edits, long? Revision, JsonElement[]? Placements, bool VolumeTunnels);
}
