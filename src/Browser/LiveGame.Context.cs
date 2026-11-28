using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Components.WebAssembly.Http;
using Microsoft.JSInterop;

namespace Ultima.Browser;

public sealed partial class LiveGame
{
    private sealed record Context(string Api, bool Enabled, string? Token, string? ProfileKey, string? PlayerUuid);
}
