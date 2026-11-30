using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Components.WebAssembly.Http;
using Microsoft.JSInterop;

namespace Ultima.Browser;

public sealed partial class LiveGame
{
    private sealed record WorldEvent(string Type, long Seq, Character[]? Characters, Character? Character, string? From, string? To,
        string? Name, string? Text, JsonElement? Op, long? MapRevision, JsonElement[]? Jobs);
}
