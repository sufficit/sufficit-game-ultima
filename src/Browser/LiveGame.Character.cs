using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Components.WebAssembly.Http;
using Microsoft.JSInterop;

namespace Ultima.Browser;

public sealed partial class LiveGame
{
    internal sealed record Character(string? Id, string? Name, double X, double Z, double Yaw);
}
